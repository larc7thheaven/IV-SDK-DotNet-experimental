using System.Globalization;

namespace Manager.UI.ConsoleCommands
{
    internal static class CoordinateParser
    {
        /// <summary>Always with a decimal point, like the output of "saveplayerpos", and with an optional comma after the number.</summary>
        public static bool TryParse(string text, out float value)
        {
            return float.TryParse(text.TrimEnd(','), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}