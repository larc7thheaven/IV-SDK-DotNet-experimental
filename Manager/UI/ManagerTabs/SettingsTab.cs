using System;
using System.Numerics;

using IVSDKDotNet;

using Manager.Classes;
using Manager.Managers;

namespace Manager.UI.ManagerTabs
{
    /// <summary>Edits the config.ini.</summary>
    internal static class SettingsTab
    {

        public static void Draw()
        {
            if (!ImGuiIV.BeginTabItem("Settings"))
                return;

            ImGuiIV.TextUnformatted("Change some IV-SDK .NET settings.");

            ImGuiIV.Spacing(3);
            if (ImGuiIV.Button("Save settings", new Vector2(210f, 0f)))
                Save();

            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Restore default settings", new Vector2(210f, 0f)))
                ImGuiIV.OpenPopup("Restore default settings?");

            ImGuiIV.CreateSimplePopupDialog("Restore default settings?", string.Format("This will reset all settings to its default value and will save the file.{0}" +
                "Are you sure you want to restore the default settings?", Environment.NewLine), true, true, true, "Yes", "No", () =>
                {
                    Config.RestoreDefaults();
                    Save();
                }, () => ImGuiIV.CloseCurrentPopup());

            if (ImGuiIV.CollapsingHeader("Main"))
            {
                ImGuiIV.Spacing(2);

                DrawSetting("CreateLogFilesInMainDirectory", ref Config.CreateLogFilesInMainDirectory,
                    string.Format("Sets if the IVSDKDotNet.log file should be created in the main directory of GTA IV or not.{0}" +
                    "If set to false, the Log files will be created in the 'logs' folder within the 'IVSDKDotNet' directory.", Environment.NewLine));

                DrawSetting("EnableAutomaticUpdateCheck", ref Config.EnableAutomaticUpdateCheck,
                    "Sets if the Manager can check for new IV-SDK .NET updates.");

                ImGuiIV.Dummy(new Vector2(0f, 4f));
            }

            if (ImGuiIV.CollapsingHeader("Keys"))
            {
                WebPagePrompt.AskToOpenWebPageButton(true, "Click here to find a list of all key names (Links to docs.microsoft.com).", Vector2.Zero, new Uri("https://docs.microsoft.com/en-us/dotnet/api/system.windows.forms.keys?view=windowsdesktop-6.0"));
                ImGuiIV.TextUnformatted("Recommended modifiers that can be used with all keys: Control, Alt, Shift.");
                ImGuiIV.Spacing(2);

                DrawSetting("SwitchCursorKey", ref Config.SwitchCursorKey,
                    string.Format("Defines the key that is used to switch the cursor visiblity which is used for script windows, the IV-SDK .NET console and manager window.{0}" +
                    "If the cursor is visible, the mouse input of GTA IV will be disabled.", Environment.NewLine));

                DrawSetting("OpenManagerWindowKey", ref Config.OpenManagerWindowKey,
                    "Defines the key that is used to open/close the IV-SDK .NET manager window.");

                DrawSetting("OpenConsoleKey", ref Config.OpenConsoleKey,
                    "Defines the key that is used to open/close the IV-SDK .NET console.");

                DrawSetting("ReloadScriptsKey", ref Config.ReloadScriptsKey,
                    "Defines the key that is used to reload all scripts.");
            }

            if (ImGuiIV.CollapsingHeader("Scripts"))
            {
                ImGuiIV.Spacing(2);

                DrawSetting("AllowScriptsToForceNoAbort", ref Config.AllowScriptsToForceNoAbort,
                    string.Format("If set to true, this makes it so that scripts which have this property set, are not able to be aborted if all scripts are being aborted via the console or manager, making it act more like an ASI mod.{0}" +
                    "It is however still possible for them to be unloaded, by either the scripts creating an error and the manager catching them, or by the user to reload each script manually via the manager.", Environment.NewLine));

                DrawSetting("PauseExecutionWhenNotInFocus", ref Config.PauseScriptExecutionWhenNotInFocus,
                    "Sets if all running scripts will pause from executing when the GTA IV window is not currently in focus.");

                DrawSetting("DoNotLoadLegacyScripts", ref Config.DoNotLoadLegacyScripts,
                    string.Format("This prevents scripts from loading if the IVSDKDotNetWrapper version the script was made with is older then the current one.{0}" +
                    "Setting this to false will load every script even if the IVSDKDotNetWrapper version the script was made with is older then the current one.", Environment.NewLine));

                DrawSetting("ReloadScriptsOnReload", ref Config.ReloadScriptsOnReload,
                    "This reloads all scripts right before loading a save, starting a new game or when switching episodes.");

                DrawSetting("LoadScriptHookDotNetScripts", ref Config.LoadScriptHookDotNetScripts,
                    "This will load your ScriptHookDotNet mods within the 'scripts' folder located in the main directory of GTA IV.");

                ImGuiIV.Dummy(new Vector2(0f, 4f));
            }

            if (ImGuiIV.CollapsingHeader("Notification"))
            {
                ImGuiIV.Spacing(2);

                DrawSetting("ShowNotifications", ref Config.ShowNotifications,
                    "If set to false, no notifications will be shown on screen. This is not recommended as you might miss important notifications.");

                ImGuiIV.Dummy(new Vector2(0f, 4f));
            }

            if (ImGuiIV.CollapsingHeader("Style"))
            {
                ImGuiIV.Spacing(2);

                DrawSetting("ImGuiStyle", ref Config.ImGuiStyle,
                    "Sets the style of the ImGui windows.\nAvailable styles: dark, classic, light");

                DrawSetting("UseCustomThemeForManagerAndConsole", ref Config.UseCustomThemeForManagerAndConsole,
                    "Sets if the IV-SDK .NET Manager and Console windows will use a custom theme instead of the one set above.");

                ImGuiIV.HelpMarker("Adjusts the scale of all fonts in ImGui-based windows (e.g., Manager and Console).");
                ImGuiIV.SameLine();
                ImGuiIV.SetNextItemWidth(200);
                ImGuiIV.DragFloat("GlobalFontScale", ref Config.GlobalFontScale, 0.01f, Config.MinimumFontScale, Config.MaximumFontScale);

                ImGuiIV.Dummy(new Vector2(0f, 4f));
            }

            if (ImGuiIV.CollapsingHeader("API"))
            {
                ImGuiIV.Spacing(2);

                DrawSetting("AllowConnections", ref Config.AllowRemoteConnections,
                    string.Format("Sets if API Connections are allowed.{0}" +
                    "If set to true, applications can connect to the IV-SDK .NET Manager via the API and see, for example, which scripts are running, or can even reload them.", Environment.NewLine));

                DrawSetting("AllowNonLocalConnections", ref Config.AllowNonLocalRemoteConnections,
                    "Also accepts API connections from other machines. When off, only applications on this PC can connect.");

                DrawSetting("AccessKey", ref Config.RemoteAccessKey,
                    "Applications on other machines have to send this text when they connect. Without one, they cannot connect at all.");

                DrawSetting("ShowNotificationOnConnection", ref Config.ShowNotificationOnConnection,
                    "Shows a notification when some application connected with the IV-SDK .NET Manager via the API.");

                DrawSetting("AllowRemoteReloadScripts", ref Config.AllowRemoteReloadScripts,
                    "Allows connected API clients to reload scripts.");

                DrawSetting("AllowRemoteLoadScripts", ref Config.AllowRemoteLoadScripts,
                    "Allows connected API clients to load scripts.");

                DrawSetting("AllowRemoteAbortScripts", ref Config.AllowRemoteAbortScripts,
                    "Allows connected API clients to abort scripts.");

                DrawSetting("AllowRemoteNativeFunctionCalls", ref Config.AllowRemoteNativeFunctionCalls,
                    string.Format("Allows connected API clients to call GTA IV Native Functions like 'ADD_EXPLOSION' or 'SET_CHAR_COORDINATES'.{0}" +
                    "As you might can tell, this could be abused in some way. Turn this off to avoid other applications being able to call those Functions.", Environment.NewLine));

                DrawSetting("AllowRemoteScriptCommands", ref Config.AllowRemoteScriptCommands,
                    "Allows connected API clients to send script commands to running scripts.");

                DrawSetting("AllowRemoteSessionInfo", ref Config.AllowRemoteSessionInfo,
                    "Allows connected API clients to read multiplayer session info (server name, player names).");

                ImGuiIV.Dummy(new Vector2(0f, 4f));
            }

            ImGuiIV.EndTabItem();
        }

        private static void DrawSetting(string name, ref bool value, string help)
        {
            ImGuiIV.HelpMarker(help);
            ImGuiIV.SameLine();
            ImGuiIV.CheckBox(name, ref value);
        }
        private static void DrawSetting(string name, ref string value, string help)
        {
            ImGuiIV.HelpMarker(help);
            ImGuiIV.SameLine();
            ImGuiIV.SetNextItemWidth(200);
            ImGuiIV.InputText(name, ref value);
        }

        private static void Save()
        {
            if (!Config.SaveSettings())
                UserNotices.Notify(NotificationType.Error, 7d, "The settings could not be saved", "Check the IV-SDK .NET console for more details.", "SETTINGS_NOT_SAVED");
        }

    }
}
