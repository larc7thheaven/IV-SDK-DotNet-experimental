using System;

using IVSDKDotNet;

namespace Manager.Classes.Game
{
    /// <summary>Reads the pool handle of the player ped directly from the game. Works on any thread.</summary>
    internal static class PlayerPedHandle
    {

        // GetPedPool allocates a wrapper on each call, and ProcessAutomobile asks thousands of times a second.
        // The game creates its ped pool once and never replaces it.
        private static volatile IVPool pedPool;

        private static IVPool GetPedPool()
        {
            return pedPool ?? (pedPool = IVPools.GetPedPool());
        }

        /// <returns>The handle, or <see cref="FrameEventHold.NoPed"/>.</returns>
        public static uint Get()
        {
            UIntPtr ped = IVPlayerInfo.FindThePlayerPed();
            if (ped == UIntPtr.Zero)
                return FrameEventHold.NoPed;

            return GetPedPool()?.GetHandle(ped) ?? FrameEventHold.NoPed;
        }
        public static bool Exists(uint handle)
        {
            IVPool pool = GetPedPool();
            return pool != null && pool.GetFromHandle(handle) != UIntPtr.Zero;
        }

    }
}
