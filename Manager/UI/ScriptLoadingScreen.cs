using System;
using System.Linq;
using System.Threading;

using IVSDKDotNet;
using IVSDKDotNet.Native;

using Manager.Managers;

namespace Manager.UI
{
    /// <summary>The loading screen of the game, shown while the scripts are constructed.</summary>
    internal static class ScriptLoadingScreen
    {
        // How long the loading screen waits for all scripts to construct before the game continues anyway
        private const int TimeoutSeconds = 120;
        private const uint LoadingTextHash = 0x5B52D1DE; // the text label below the picture

        /// <summary>
        /// Shows the loading screen until the constructors of all scripts are done. Whatever happens, the game continues after it.
        /// </summary>
        public static void Show()
        {
            Natives.PAUSE_GAME();
            Natives.TRIGGER_LOADING_MUSIC_ON_NEXT_FADE();
            Natives.FORCE_LOADING_SCREEN(true);

            // Store and replace text of text label
            string originalText = IVText.TheIVText.Get(LoadingTextHash, string.Empty);
            string shownLoadingText = null;
            void ShowLoadingText(string text)
            {
                if (text == shownLoadingText)
                    return;

                shownLoadingText = text;
                IVText.TheIVText.ReplaceTextOfTextLabel(LoadingTextHash, text);
            }

            try
            {
                ShowLoadingText("Waiting for scripts to finish constructing...");

                // Unnecessary, but i do like the user to atleast see the text once so they know the scripts are currently constructing
                // Also they get to hear the loading music which is nice (even tho it kicks in relatively late, but i deffo dont want to wait just for the music to begin)
                WaitWhileProcessingWindowMessages(TimeSpan.FromSeconds(3d));

                // Launching the script threads will start to construct all scripts that have not been constructed yet
                ScriptManager.CreateAndLaunchAllScriptThreads();

                // Wait for all scripts to finish constructing so that this method is not leaving the stack and
                // potentionally corrupt certain things because the gtathread is switching from the dummy thread
                // back to its original thread.
                // Never wait forever: a constructor that deadlocks or never returns would otherwise keep the game on this
                // loading screen. After the timeout the game continues; such scripts start once their constructor returns.
                DateTime constructDeadline = DateTime.UtcNow.AddSeconds(TimeoutSeconds);
                while (!ScriptManager.AreAllScriptsConstructed())
                {
                    if (DateTime.UtcNow > constructDeadline)
                    {
                        string[] stillConstructing = ScriptManager.GetActiveScriptsSnapshot()
                            .Where(x => !x.RemovedFromManager && !x.WasConstructed())
                            .Select(x => x.TheFileInfo.FileName)
                            .ToArray();

                        Logger.LogWarningEx("Stopped waiting for scripts to finish constructing after {0} seconds. Still constructing: {1}. The game continues; these scripts start when their constructor returns.",
                            TimeoutSeconds, string.Join(", ", stillConstructing));
                        break;
                    }

                    IVGrcWindow.ProcessWindowMessage(); // Keep processing window messages so the OS doesnt think the game froze

                    ScriptManager.TryGetConstructionProgress(out int constructedScripts, out int scriptsToConstruct);
                    ShowLoadingText(string.Format("Constructed {0} out of {1} scripts...", constructedScripts, scriptsToConstruct));

                    ScriptManager.TickAllScriptThreads(50); // Keep them threads tickin'
                    Thread.Sleep(1);
                }
            }
            finally
            {
                Natives.UNPAUSE_GAME();
                Natives.PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_GAME_INFO_BEEP_LEFT");
                Natives.PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_GAME_INFO_BEEP_RIGHT");
                Natives.FORCE_LOADING_SCREEN(false);

                // Restore text of text label back to original
                if (shownLoadingText != null)
                    IVText.TheIVText.ReplaceTextOfTextLabel(LoadingTextHash, originalText);
            }
        }

        private static void WaitWhileProcessingWindowMessages(TimeSpan waitTime)
        {
            DateTime waitUntil = DateTime.UtcNow.Add(waitTime);

            do
            {
                IVGrcWindow.ProcessWindowMessage();
                Thread.Sleep(1);
            }
            while (DateTime.UtcNow < waitUntil);
        }
    }
}
