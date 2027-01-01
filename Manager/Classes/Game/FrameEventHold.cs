using System;

namespace Manager.Classes.Game
{
    /// <summary>
    /// Decides when the per-frame events (ProcessCamera, ProcessAutomobile, ProcessPad, Drawing, ImGui drawing, KeyDown) are held back from scripts.
    /// While a save loads, and whenever the game replaces the player ped (respawn, model change, some missions), a handle that a script cached
    /// in its Tick belongs to something that no longer exists. A native that gets it reads freed memory and crashes the game.
    /// The events go on after the scripts ticked a few times with the new player.
    /// </summary>
    internal sealed class FrameEventHold
    {

        /// <summary>What the handle function returns when there is no player ped.</summary>
        public const uint NoPed = uint.MaxValue;

        private const int TicksWithPlayerNeeded = 2;
        private const double MaximumSeconds = 60d;

        #region Variables
        // The pool handle includes the generation of its slot, so a new ped in the same slot has another handle
        private readonly Func<uint> getPlayerPedHandle;
        private readonly Func<uint, bool> doesPedExist;
        private readonly Func<DateTime> getUtcNow;

        // Written by the main thread, also read by the render thread
        private volatile bool isHolding;
        private volatile uint handleAtLastTick;
        private volatile bool isHandleAtLastTickKnown;

        private int ticksWithPlayer;
        private DateTime startedAt;
        private int playerChangesLogged;
        private bool logEnd; // only when its start was logged too
        #endregion

        #region Constructor
        public FrameEventHold(Func<uint> getPlayerPedHandle, Func<uint, bool> doesPedExist, Func<DateTime> getUtcNow = null)
        {
            this.getPlayerPedHandle = getPlayerPedHandle;
            this.doesPedExist = doesPedExist;
            this.getUtcNow = getUtcNow ?? (() => DateTime.UtcNow);
        }
        #endregion

        #region Methods
        /// <summary>A save is about to load, a new game starts or the episode changes.</summary>
        public void BeginForLoading()
        {
            Begin(true);
            Logger.Log("[Manager] A save is loading (or a new game / episode starts): ProcessCamera, ProcessAutomobile, ProcessPad, Drawing, OnImGuiRendering and KeyDown are held back from scripts until the player exists again.");
        }
        private void Begin(bool log)
        {
            ticksWithPlayer = 0;
            startedAt = getUtcNow();
            logEnd = log;
            isHolding = true;
        }

        /// <summary>Call this after every Tick of the scripts. Ends the hold once they ticked often enough with the player.</summary>
        public void OnScriptsTicked()
        {
            handleAtLastTick = getPlayerPedHandle();
            isHandleAtLastTickKnown = true;

            if (!isHolding)
                return;

            ticksWithPlayer = handleAtLastTick == NoPed ? 0 : ticksWithPlayer + 1;
            double heldSeconds = (getUtcNow() - startedAt).TotalSeconds;

            if (ticksWithPlayer >= TicksWithPlayerNeeded)
            {
                isHolding = false;
                if (logEnd)
                    Logger.LogEx("[Manager] The player exists and scripts ticked {0} times with it: per-frame script events resume ({1:0.0} s after the hold began).", ticksWithPlayer, heldSeconds);
            }
            else if (heldSeconds > MaximumSeconds)
            {
                isHolding = false;
                Logger.LogWarningEx("[Manager] Per-frame script events resume after {0:0} s although the player was not found: the hold does not last longer than that.", heldSeconds);
            }
        }
        #endregion

        #region Functions
        /// <summary>For events of the game's main thread. Starts a hold when the player ped changed since the last Tick.</summary>
        public bool ShouldHold()
        {
            if (isHolding)
                return true;

            uint current = getPlayerPedHandle();
            if (!IsChanged(current))
                return false;

            // Respawns happen a lot in a session: log the first ones, then only every 50th
            playerChangesLogged++;
            Begin(playerChangesLogged <= 10 || playerChangesLogged % 50 == 0);
            if (logEnd)
                Logger.LogEx("[Manager] The player ped changed (handle 0x{0:X8} -> 0x{1:X8}, e.g. a respawn or model change; #{2}): per-frame script events are held until the scripts ticked with the new one.",
                    handleAtLastTick, current, playerChangesLogged);

            return true;
        }
        /// <summary>For events of other threads. Only reads, a hold is started by the events of the main thread.</summary>
        public bool ShouldHoldOnOtherThread()
        {
            return isHolding || IsChanged(getPlayerPedHandle());
        }

        private bool IsChanged(uint current)
        {
            uint last = handleAtLastTick;
            if (!isHandleAtLastTickKnown || current == last)
                return false;

            // A script that follows several players (split screen, co-op) switches the player in focus, also in the middle of a
            // frame. Then the previous ped still exists and every handle the scripts cached stays valid: nothing to hold back.
            return current == NoPed || last == NoPed || !doesPedExist(last);
        }
        #endregion

    }
}
