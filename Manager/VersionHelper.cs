using System;
using System.Diagnostics;
using System.IO;

namespace Manager
{
    /// <summary>Version comparison for file versions, dependency requirements ('>= 1.5') and the update check.</summary>
    internal static class VersionHelper
    {

        public static bool DoesFileVersionMatchGivenVersionWithWildcards(string filePath, string version)
        {
            if (string.IsNullOrWhiteSpace(version))
                return true;
            if (!File.Exists(filePath))
                return true;

            // Get wildcard type
            FileVersionWildcards wildcards = GetWildcardsFromVersion(version);

            // Remove the wildcards from the string
            version = version.Replace("=", "").Replace(">", "").Replace("<", "").Trim();

            int comparison = CompareVersions(FileVersionInfo.GetVersionInfo(filePath).FileVersion, version);

            switch (wildcards)
            {
                case FileVersionWildcards.Larger:
                    return comparison > 0;
                case FileVersionWildcards.LargerOrEqual:
                    return comparison >= 0;
                case FileVersionWildcards.Lower:
                    return comparison < 0;
                case FileVersionWildcards.LowerOrEqual:
                    return comparison <= 0;
                default: // None, Equal
                    return comparison == 0;
            }
        }

        /// <summary>
        /// Compares two dotted version strings numerically ("1.10" is greater than "1.9"; a missing part counts as 0, so "1.9" equals "1.9.0.0").
        /// Text after the leading numbers, like " (built by ...)" in file versions, is ignored. Falls back to an ordinal string comparison
        /// when either side has no leading number.
        /// </summary>
        /// <returns>Negative when <paramref name="a"/> is lower, 0 when equal, positive when greater.</returns>
        public static int CompareVersions(string a, string b)
        {
            int[] partsA = ParseVersionParts(a);
            int[] partsB = ParseVersionParts(b);

            if (partsA == null || partsB == null)
                return string.CompareOrdinal(a?.Trim(), b?.Trim());

            for (int i = 0; i < Math.Max(partsA.Length, partsB.Length); i++)
            {
                int partA = i < partsA.Length ? partsA[i] : 0;
                int partB = i < partsB.Length ? partsB[i] : 0;

                if (partA != partB)
                    return partA.CompareTo(partB);
            }

            return 0;
        }
        private static int[] ParseVersionParts(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
                return null;

            System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(version.Trim(), @"^\d+(\.\d+)*");
            if (!match.Success)
                return null;

            string[] parts = match.Value.Split('.');
            int[] numbers = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], out numbers[i]))
                    return null; // Too large for int
            }
            return numbers;
        }
        public static FileVersionWildcards GetWildcardsFromVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
                return FileVersionWildcards.None;
            if (version.Length < 2)
                return FileVersionWildcards.None;

            string firstTwoChars = new string(new char[] { version[0], version[1] });

            if (firstTwoChars.Contains("<") && firstTwoChars.Contains("="))
                return FileVersionWildcards.LowerOrEqual;
            if (firstTwoChars.Contains(">") && firstTwoChars.Contains("="))
                return FileVersionWildcards.LargerOrEqual;

            if (firstTwoChars.Contains("<"))
                return FileVersionWildcards.Lower;
            if (firstTwoChars.Contains(">"))
                return FileVersionWildcards.Larger;

            if (firstTwoChars.Contains("=") || firstTwoChars.Contains("=="))
                return FileVersionWildcards.Equal;

            return FileVersionWildcards.None;
        }

    }
}
