using System;
using System.Windows.Forms;

namespace Manager.UI.Input
{
    /// <summary>Parses hotkey strings from the ini, like "F8" or "Control+F10" (also "Control+Shift+F10").</summary>
    internal static class HotkeyParser
    {

        /// <summary>
        /// Parses <paramref name="keyString"/> case-insensitively. Every part before the last '+' is a modifier
        /// (Control, Shift, Alt); the last part is the key.
        /// </summary>
        /// <returns>False when the string is empty or any part is not a known key; <paramref name="modifiers"/> and <paramref name="key"/> are then <see cref="Keys.None"/>.</returns>
        public static bool TryParse(string keyString, out Keys modifiers, out Keys key)
        {
            modifiers = Keys.None;
            key = Keys.None;

            if (string.IsNullOrWhiteSpace(keyString))
                return false;

            string[] parts = keyString.Split('+');
            Keys parsedModifiers = Keys.None;

            for (int i = 0; i < parts.Length - 1; i++)
            {
                // Enum.TryParse also accepts numbers and ignores surrounding spaces
                if (!Enum.TryParse(parts[i], true, out Keys modifier) || (modifier & Keys.Modifiers) == Keys.None || (modifier & ~Keys.Modifiers) != Keys.None)
                    return false;

                parsedModifiers |= modifier;
            }

            if (!Enum.TryParse(parts[parts.Length - 1], true, out Keys parsedKey) || parsedKey == Keys.None)
                return false;

            modifiers = parsedModifiers;
            key = parsedKey;
            return true;
        }

        /// <summary>
        /// Checks whether a key press matches <paramref name="keyString"/>. A hotkey with modifiers needs exactly those modifiers held;
        /// a hotkey without modifiers matches its key whatever modifiers are held.
        /// </summary>
        public static bool IsMatch(string keyString, Keys pressedModifiers, Keys pressedKeyCode)
        {
            if (!TryParse(keyString, out Keys modifiers, out Keys key))
                return false;

            if (pressedKeyCode != key)
                return false;

            return modifiers == Keys.None || pressedModifiers == modifiers;
        }

    }
}
