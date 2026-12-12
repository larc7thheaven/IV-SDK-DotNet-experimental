using System;
using System.Windows.Forms;

using Manager.Classes;

namespace Manager.UI
{
    /// <summary>
    /// Runs the Manager's hotkeys (ini settings like "Control+F10") on each key press.
    /// </summary>
    internal static class KeyChecker
    {

        private static bool CheckIsKeyPressed(string keyString, KeyEventArgs e)
        {
            return HotkeyParser.IsMatch(keyString, e.Modifiers, e.KeyCode);
        }

        public static void CheckAll(KeyEventArgs e)
        {
            CheckSwitchCursorKeyPressed(e);
            CheckOpenManagerWindowKeyPressed(e);
            CheckOpenConsoleKeyPressed(e);
            CheckReloadScriptsKeyPressed(e);
        }

        public static void CheckSwitchCursorKeyPressed(KeyEventArgs e)
        {

            if (CheckIsKeyPressed(Config.SwitchCursorKey, e))
                Main.Instance.SwitchImGuiForceCursorProperty = true;
        }
        public static void CheckOpenManagerWindowKeyPressed(KeyEventArgs e)
        {
            if (CheckIsKeyPressed(Config.OpenManagerWindowKey, e))
                ManagerUI.IsConfigUIOpened = !ManagerUI.IsConfigUIOpened;
        }
        public static void CheckOpenConsoleKeyPressed(KeyEventArgs e)
        {
            if (CheckIsKeyPressed(Config.OpenConsoleKey, e))
                ConsoleUI.ToggleConsole();
        }
        public static void CheckReloadScriptsKeyPressed(KeyEventArgs e)
        {
            if (CheckIsKeyPressed(Config.ReloadScriptsKey, e))
            {
                Main.Instance.LoadScripts();
                NotificationUI.ShowNotification(NotificationType.Info, DateTime.UtcNow.AddSeconds(3.5d), "Scripts reloaded", "All scripts were reloaded by hotkey.", "RELOADED_SCRIPTS_BY_HOTKEY");
            }
        }

    }
}
