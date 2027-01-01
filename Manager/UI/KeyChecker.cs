using System.Windows.Forms;

using Manager.Classes;
using Manager.Managers;

namespace Manager.UI
{
    /// <summary>
    /// Runs the Manager's hotkeys (ini settings like "Control+F10") on each key press.
    /// </summary>
    internal static class KeyChecker
    {

        public static void CheckAll(KeyEventArgs e)
        {
            if (IsPressed(Config.SwitchCursorKey, e))
                Main.Instance.SwitchImGuiForceCursorProperty = true;
            if (IsPressed(Config.OpenManagerWindowKey, e))
                ManagerUI.IsConfigUIOpened = !ManagerUI.IsConfigUIOpened;
            if (IsPressed(Config.OpenConsoleKey, e))
                ConsoleUI.ToggleConsole();
            if (IsPressed(Config.ReloadScriptsKey, e))
            {
                ScriptLoader.LoadAllScripts();
                UserNotices.Notify(NotificationType.Info, 3.5d, "Scripts reloaded", "All scripts were reloaded by hotkey.", "RELOADED_SCRIPTS_BY_HOTKEY");
            }
        }
        private static bool IsPressed(string hotkey, KeyEventArgs e)
        {
            return HotkeyParser.IsMatch(hotkey, e.Modifiers, e.KeyCode);
        }

    }
}
