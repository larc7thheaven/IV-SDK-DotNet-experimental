using System;

namespace Manager.Classes.Game
{
    /// <summary>
    /// Decides if scripts get an event right now. They do not while the game is not in focus (Scripts.PauseExecutionWhenNotInFocus),
    /// and the per-frame events are also held back while the player is being replaced (see <see cref="FrameEventHold"/>).
    /// </summary>
    internal sealed class ScriptEventGate
    {
        private readonly Func<bool> shouldPauseWithoutFocus;
        private readonly Func<bool> isNetworkGame;
        private readonly FrameEventHold hold;
        private bool wasPauseLogged;

        /// <param name="shouldPauseWithoutFocus">The setting is on and the window of the game is not in focus.</param>
        public ScriptEventGate(Func<bool> shouldPauseWithoutFocus, Func<bool> isNetworkGame, FrameEventHold hold)
        {
            this.shouldPauseWithoutFocus = shouldPauseWithoutFocus;
            this.isNetworkGame = isNetworkGame;
            this.hold = hold;
        }

        /// <summary>
        /// Never during a network game (also not when a script makes the game believe in one through GameHooks): the other machines
        /// go on, so a script that stops answering them only because of an Alt+Tab would lose its connection.
        /// </summary>
        public bool IsPaused()
        {
            return shouldPauseWithoutFocus() && !isNetworkGame();
        }

        /// <summary>For Tick, which goes on while the other events are held back: the hold ends after a few of them.</summary>
        public bool AllowsTick()
        {
            if (!IsPaused())
                return true;

            if (!wasPauseLogged)
            {
                wasPauseLogged = true;
                Logger.Log("[Manager] Scripts are paused while the GTA IV window is not in focus (only logged once). A script with its own network connection, such as a co-op mod, can time out meanwhile: set PauseExecutionWhenNotInFocus to false in the Scripts section of IVSDKDotNet\\config.ini to keep scripts running.");
            }
            return false;
        }
        /// <summary>For the per-frame events of the game's main thread.</summary>
        public bool AllowsFrameEvent()
        {
            return !IsPaused() && !hold.UpdateAndCheckHold();
        }
        /// <summary>For Drawing, which the game raises on its render thread.</summary>
        public bool AllowsDrawing()
        {
            return !IsPaused() && !hold.ShouldHold();
        }
        /// <summary>For OnImGuiRendering. Windows of scripts stay visible without the focus.</summary>
        public bool AllowsImGuiRendering()
        {
            return !hold.ShouldHold();
        }
        /// <summary>For KeyDown. KeyUp always goes to scripts: a key that was held before has to come up.</summary>
        /// <remarks>Also closed without the focus during a network game, because the key was meant for another window.</remarks>
        public bool AllowsKeyDown()
        {
            return !shouldPauseWithoutFocus() && !hold.UpdateAndCheckHold();
        }
    }
}
