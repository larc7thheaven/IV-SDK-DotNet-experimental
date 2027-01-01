using System;

using static IVSDKDotNet.Native.Natives;

namespace Manager.Classes.Game
{
    internal static class AnniversaryEvents
    {

        #region Variables
        private static bool shouldCelebrateGTAIVBirthday;
        #endregion

        public static void Init()
        {
            DateTime dtNow = DateTime.UtcNow;

            if (dtNow.Day == 4 && dtNow.Month == 7)
                Logger.Log("Happy birthday to ItsClonkAndre!");
            if (dtNow.Day == 22 && dtNow.Month == 10)
                Logger.LogEx("IV-SDK .NET got {0} years old today!", dtNow.Year - 2022);
            if (dtNow.Day == 29 && dtNow.Month == 4)
            {
                Logger.LogEx("GTA IV got {0} years old today! Big thanks to Rockstar North and Rockstar Toronto for this masterpiece! And happy birthday GTA IV!", dtNow.Year - 2008);
                shouldCelebrateGTAIVBirthday = true;
            }
        }

        public static void Process(int playerPedHandle)
        {
            if (!shouldCelebrateGTAIVBirthday)
                return;

            shouldCelebrateGTAIVBirthday = false;

            TRIGGER_MISSION_COMPLETE_AUDIO(58);

            if (playerPedHandle != 0)
                _TASK_PLAY_ANIM_FACIAL(playerPedHandle, "plyr_mood_happy", "facials@m_hi", 1f, 1, 0, -1);
        }

    }
}
