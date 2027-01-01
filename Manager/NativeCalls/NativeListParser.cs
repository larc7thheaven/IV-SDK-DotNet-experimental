using System;
using System.Collections.Generic;

namespace Manager.NativeCalls
{
    /// <summary>Parses the lines of natives.txt ("NAME=0x1234ABCD", "//" comments allowed) into a name to hash table.</summary>
    internal static class NativeListParser
    {

        /// <param name="lines">The lines of the file.</param>
        /// <param name="onInvalidLine">Called with the 1-based line number and the line for each line that is not a comment and cannot be parsed.</param>
        public static Dictionary<string, uint> Parse(IList<string> lines, Action<int, string> onInvalidLine)
        {
            Dictionary<string, uint> hashes = new Dictionary<string, uint>(lines.Count);

            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                line = line.Trim();

                if (line.StartsWith("//", StringComparison.Ordinal))
                    continue;

                string[] arr = line.Split('=');

                if (arr.Length != 2 || !TryParseHash(arr[1].Trim(), out uint hash))
                {
                    onInvalidLine?.Invoke(i + 1, line);
                    continue;
                }

                string name = arr[0].Trim();
                if (name.Length == 0)
                {
                    onInvalidLine?.Invoke(i + 1, line);
                    continue;
                }

                hashes[name] = hash;
            }

            return hashes;
        }

        private static bool TryParseHash(string text, out uint hash)
        {
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(2);

            return uint.TryParse(text, System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out hash);
        }

    }
}
