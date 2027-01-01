using System;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Threading;

using IVSDKDotNet;
using IVSDKDotNet.Native;

using Manager.Classes.Downloads;
using Manager.Classes.Game;
using Manager.Classes.Remote;
using Manager.Classes.Scripts;
using Manager.Classes.ConsoleCommands;
using Manager.Managers;
using Manager.UI.ImGuiHelpers;

namespace Manager.UI.ConsoleCommands
{
    /// <summary>
    /// The commands of the Manager itself. <see cref="ConsoleCommandManager.Init"/> finds them by their attributes.
    /// They run on the render thread, or on the thread of the script that executes them.
    /// </summary>
    internal static class DefaultCommands
    {
        private static UpdateChecker updateChecker;
        private static RemoteConnectionManager connectionManager;

        public static void Init(UpdateChecker updateChecker, RemoteConnectionManager connectionManager)
        {
            DefaultCommands.updateChecker = updateChecker;
            DefaultCommands.connectionManager = connectionManager;
        }

        [LocalCommandName("help")]
        [LocalCommandDesc("Lists all commands with brief descriptions, or shows detailed info for a specific command.")]
        [LocalCommandSuggestions(dynamicSuggestions: DynamicConsoleCommandSuggestions.ConsoleCommands)]
        private static void HelpCommand(string[] args)
        {
            if (args.Length != 0) // Show description of a single command
            {
                string command = args[0].ToLowerInvariant();
                
                // Try to find the command
                LocalConsoleCommand localConsoleCommand = ConsoleCommandManager.GetLocalCommand(command);

                if (localConsoleCommand == null)
                {
                    Logger.LogWarningEx("Could not find command with the name '{0}'.", command);
                    return;
                }

                if (localConsoleCommand.RequiresInGame)
                    Logger.LogWarning("Note that this command only works while in-game!");

                if (localConsoleCommand.DetailedDescription != null)
                {
                    for (int i = 0; i < localConsoleCommand.DetailedDescription.Length; i++)
                    {
                        string desc = localConsoleCommand.DetailedDescription[i];

                        // To avoid needing to populate the array with the same string as the short description,
                        // we can simply use this wildcard which will tell us to use the short description.
                        if (desc == "*")
                            desc = localConsoleCommand.Description;

                        Logger.Log(desc);
                    }
                }
                else
                {
                    Logger.Log(localConsoleCommand.Description);
                }
            }
            else // Show all commands
            {
                Logger.LogWarning("======================== COMMANDS ========================");
                Logger.LogWarningEx("There are currently {0} local commands available.", ConsoleCommandManager.LocalCommands.Length);

                foreach (LocalConsoleCommand command in ConsoleCommandManager.LocalCommands)
                    Logger.LogEx("{0} - {1}", string.Join(", ", command.Names), command.Description);

                Logger.LogWarning("==========================================================");
            }
        }

        [LocalCommandName("clear")]
        [LocalCommandDesc("Clears the console.")]
        private static void ClearCommand(string[] args)
        {
            ConsoleUI.Clear();
        }

        [LocalCommandName("forceflush")]
        [LocalCommandDesc("Forces the console output to be written to the log file.")]
        private static void ForceFlushCommand(string[] args)
        {
            Logger.ForceFlush();
        }

        [LocalCommandName("checkforupdates")]
        [LocalCommandDesc("Checks if there is an update available for IV-SDK .NET.")]
        private static void CheckForUpdatesCommand(string[] args)
        {
            updateChecker.CheckForUpdates(false);
        }

        [LocalCommandName("autosave")]
        [LocalCommandDesc("Performs an instant autosave.")]
        [LocalCommandOptions(requiresInGame: true)]
        private static void AutosaveCommand(string[] args)
        {
            MainThreadQueues.QueueAction(() => Natives.DO_AUTO_SAVE());
        }

        [LocalCommandName("save")]
        [LocalCommandDesc("Opens the save menu.")]
        [LocalCommandOptions(requiresInGame: true)]
        private static void SaveCommand(string[] args)
        {
            MainThreadQueues.QueueAction(() => Natives.ACTIVATE_SAVE_MENU());
        }

        [LocalCommandName("saveplayerpos")]
        [LocalCommandDesc("Saves the current position and heading of the player.")]
        [LocalCommandOptions(requiresInGame: true)]
        private static void SavePlayerPosCommand(string[] args)
        {
            try
            {
                Natives.GET_CHAR_COORDINATES(GameState.PlayerPedHandle, out Vector3 playerPos);
                Natives.GET_CHAR_HEADING(GameState.PlayerPedHandle, out float playerHeading);

                string str = string.Format("X: {0}, Y: {1}, Z: {2}, H: {3}",
                    playerPos.X.ToString(CultureInfo.InvariantCulture),
                    playerPos.Y.ToString(CultureInfo.InvariantCulture),
                    playerPos.Z.ToString(CultureInfo.InvariantCulture),
                    playerHeading.ToString(CultureInfo.InvariantCulture));

                ClipboardText.Set(str);

                Logger.Log("Current player position and heading should've been saved to clipboard!");
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("An error occured while trying to save player position and heading to clipboard! Details: {0}", ex);
            }
        }

        [LocalCommandName("testlongtext")]
        [LocalCommandDesc("Shows a text that is longer than its game label, to check that long mod messages are not cut off.")]
        [LocalCommandOptions(requiresInGame: true)]
        private static void TestLongTextCommand(string[] args)
        {
            MainThreadQueues.QueueAction(() =>
            {
                // The label mods such as LibertyTweaks write their messages to
                const string label = "PLACEHOLDER_1";
                const string text = "This is a test of a long mod message. The game only has room for a short text here. " +
                    "You can read all of it when the last two words are: THE END";

                if (!Natives.DOES_TEXT_LABEL_EXIST(label))
                    Logger.LogEx("Long text test: the game texts have no label {0}, this tests a missing label.", label);

                string original = IVText.TheIVText.Get(label);
                IVText.TheIVText.ReplaceTextOfTextLabel(label, text);

                string lookedUp = IVText.TheIVText.Get(label);
                if (lookedUp == text)
                    Logger.LogEx("Long text test: OK. The label had {0} characters, the game now gets all {1}. The help box should end with THE END.", original.Length, text.Length);
                else
                    Logger.LogErrorEx("Long text test: FAILED. The game gets {0} of {1} characters: {2}", lookedUp.Length, text.Length, lookedUp);

                Natives.PRINT_HELP(label);

                // Put the original text back, unless a mod has written another one meanwhile
                DelayedActionManager.StartDelayedAction("Ending long text test", DateTime.UtcNow.AddSeconds(15d), () =>
                {
                    MainThreadQueues.QueueAction(() =>
                    {
                        if (IVText.TheIVText.Get(label) == lookedUp)
                            IVText.TheIVText.ReplaceTextOfTextLabel(label, original);
                    });
                });
            });
        }

        [LocalCommandName("abortscripts")]
        [LocalCommandDesc("Aborts all currently running scripts.")]
        private static void AbortScriptsCommand(string[] args)
        {
            MainThreadQueues.QueueScriptControl(() => ScriptManager.AbortScripts(null, AbortReason.Console, true));
        }

        [LocalCommandName("abortscript")]
        [LocalCommandDesc("Aborts a single script.", new string[] { "*", "Example usage: abortscript MyScript.ivsdk.dll" })]
        [LocalCommandOptions(requiredArgumentsCount: 1)]
        [LocalCommandSuggestions(dynamicSuggestions: DynamicConsoleCommandSuggestions.ActiveScripts)]
        private static void AbortScriptCommand(string[] args)
        {
            string scriptName = string.Join(" ", args); // file names can contain spaces
            MainThreadQueues.QueueScriptControl(() =>
            {
                FoundScript fs = ScriptManager.GetFoundScript(scriptName);

                if (fs != null)
                    ScriptManager.AbortScript(fs, AbortReason.Console, true, forceAbort: true);
                else
                    Logger.LogWarningEx("Could not find script {0}. Script might already be aborted.", scriptName);
            });
        }

        [LocalCommandName("reloadscripts")]
        [LocalCommandDesc("Reloads all scripts.")]
        private static void ReloadScriptsCommand(string[] args)
        {
            MainThreadQueues.QueueScriptControl(() => ScriptLoader.ReloadAllScripts());
        }

        [LocalCommandName("loadscript")]
        [LocalCommandDesc("Loads a single script.", new string[] { "*", "Example usage: loadscript MyScript.ivsdk.dll" })]
        [LocalCommandOptions(requiredArgumentsCount: 1)]
        private static void LoadScriptCommand(string[] args)
        {
            // File names can contain spaces, which split them into several arguments
            string scriptName = string.Join(" ", args);
            MainThreadQueues.QueueScriptControl(() => ScriptLoader.LoadScript(scriptName));
        }

        [LocalCommandName("startapi")]
        [LocalCommandDesc("Starts the IV-SDK .NET Manager API.")]
        private static void StartAPICommand(string[] args)
        {
            MainThreadQueues.QueueScriptControl(() => connectionManager.Start(true));
        }

        [LocalCommandName("stopapi")]
        [LocalCommandDesc("Stops the IV-SDK .NET Manager API.")]
        private static void StopAPICommand(string[] args)
        {
            MainThreadQueues.QueueScriptControl(connectionManager.Stop);
        }

        [LocalCommandName("manager", "mgr")]
        [LocalCommandDesc("Toggles the manager window of IV-SDK .NET.")]
        private static void ToggleManagerWindowCommand(string[] args)
        {
            ManagerUI.IsOpen = !ManagerUI.IsOpen;
        }

        [LocalCommandName("publicfields", "pf")]
        [LocalCommandDesc("Toggles the public fields window of a script.", new string[] { "*", "Example usage: publicfields MyScript.ivsdk.dll" })]
        [LocalCommandOptions(requiredArgumentsCount: 1)]
        [LocalCommandSuggestions(dynamicSuggestions: DynamicConsoleCommandSuggestions.ActiveScripts)]
        private static void TogglePublicFieldsWindowCommand(string[] args)
        {
            string scriptName = string.Join(" ", args); // file names can contain spaces

            FoundScript foundScript = ScriptManager.GetFoundScript(scriptName);

            if (foundScript == null)
            {
                Logger.LogWarning("Could not find script by that name. Usage: publicfields MyScript.Main (actual name) OR publicfields MyScript/MyScript.ivsdk.dll (file name)");
                return;
            }

            if (!foundScript.WasConstructed())
                return;

            PublicFieldsWindow.SetOpen(foundScript, !PublicFieldsWindow.IsOpen(foundScript));
        }

        [LocalCommandName("teleport", "tp")]
        [LocalCommandDesc("Teleports the player to the given coordinates.", new string[] { "*", "Example usage: teleport X, Y, Z" })]
        [LocalCommandOptions(requiresInGame: true, requiredArgumentsCount: 3)]
        private static void TeleportCommand(string[] args)
        {
            if (!TryParseCoordinate(args[0], out float x) || !TryParseCoordinate(args[1], out float y) || !TryParseCoordinate(args[2], out float z))
            {
                Logger.LogWarning("Teleport usage: teleport X Y Z");
                return;
            }

            MainThreadQueues.QueueAction(() =>
            {
                IVPed player = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
                if (player == null) // gone since the command was entered
                    return;

                player.Teleport(new Vector3(x, y, z), false, true);
                Logger.LogEx("Teleported the player to location X: {0}, Y: {1}, Z: {2}", x, y, z);
            });
        }

        [LocalCommandName("docs")]
        [LocalCommandDesc("Opens the official IV-SDK .NET GitHub Documentation in your default webbrowser.")]
        private static void DocsCommand(string[] args)
        {
            WebPagePrompt.OpenDocumentation();
        }

        [LocalCommandName("quit", "exit", "close")]
        [LocalCommandDesc("Closes the game.")]
        private static void QuitCommand(string[] args)
        {
            CLR.CLRBridge.ForceShutdown();
            Thread.Sleep(1000);
            Process.GetCurrentProcess().Kill();
        }

        /// <summary>Always with a decimal point, like the output of "saveplayerpos", and with an optional comma after the number.</summary>
        private static bool TryParseCoordinate(string text, out float value)
        {
            return float.TryParse(text.TrimEnd(','), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

    }
}
