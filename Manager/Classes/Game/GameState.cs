using System;

using IVSDKDotNet.Native;

using IVSDKDotNet.Internal;
using Manager.Extensions;
using Manager.Managers;

namespace Manager.Classes.Game
{
    /// <summary>What the Manager knows about the running game. Main keeps it up to date.</summary>
    internal static class GameState
    {
        private static int playerPedHandle;
        private static int playerVehicleHandle;

        /// <summary>The ped of the player in the last frame.</summary>
        public static int PlayerPedHandle => playerPedHandle;
        /// <summary>The vehicle the player uses or enters in the last frame, or 0.</summary>
        public static int PlayerVehicleHandle => playerVehicleHandle;

        public static bool IsWindowInFocus { get; private set; }
        /// <summary>The focus state scripts were last told with RAGE.OnWindowFocusChanged.</summary>
        public static bool LastReportedFocus { get; private set; }

        /// <summary>Starts to watch if the window of the game is in focus.</summary>
        public static void Init()
        {
            System.Diagnostics.Process game = System.Diagnostics.Process.GetCurrentProcess();

            // Scripts and hotkeys pause while the window is not in focus, so this also is how long they stay paused after it got the focus back
            TaskManager.StartTimer(Guid.Empty, 250, () =>
            {
                IsWindowInFocus = game.IsInFocus();

                if (IsWindowInFocus != LastReportedFocus)
                {
                    ManagerAccess.RaiseOnWindowFocusChanged(IsWindowInFocus);
                    LastReportedFocus = IsWindowInFocus;
                }
            });
        }

        // NEEDS TO BE CALLED FROM THE MAIN THREAD!
        public static void UpdatePlayer()
        {
            Natives.GET_PLAYER_CHAR(Natives.CONVERT_INT_TO_PLAYERINDEX(Natives.GET_PLAYER_ID()), out playerPedHandle);
            Natives.GET_CAR_CHAR_IS_USING(playerPedHandle, out playerVehicleHandle);
        }
    }
}
