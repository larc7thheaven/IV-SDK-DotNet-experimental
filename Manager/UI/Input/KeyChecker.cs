using System.Windows.Forms;

using IVSDKDotNet;

using Manager.Configuration;
using Manager.Scripts;
using Manager.Common;

namespace Manager.UI.Input
{
    /// <summary>
    /// Runs the Manager's hotkeys (ini settings like "Control+F10") on each key press.
    /// </summary>
    internal static class KeyChecker
    {

        public static void CheckAll(KeyEventArgs e)
        {
            if (IsPressed(Config.SwitchCursorKey, e))
                ImGuiIV.ForceCursor = !ImGuiIV.ForceCursor;
            if (IsPressed(Config.OpenManagerWindowKey, e))
                ManagerUI.IsOpen = !ManagerUI.IsOpen;
            if (IsPressed(Config.OpenConsoleKey, e))
                ConsoleUI.ToggleConsole();
            if (IsPressed(Config.ReloadScriptsKey, e))
            {
                ScriptLoader.ReloadAllScripts();
                UserNotices.Notify(NotificationType.Info, 3.5d, "Scripts reloaded", "All scripts were reloaded by hotkey.", "RELOADED_SCRIPTS_BY_HOTKEY");
            }
        }
        private static bool IsPressed(string hotkey, KeyEventArgs e)
        {
            return HotkeyParser.IsMatch(hotkey, e.Modifiers, e.KeyCode);
        }

    }
}
