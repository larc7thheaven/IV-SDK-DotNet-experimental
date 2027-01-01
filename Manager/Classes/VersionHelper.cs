using System;
using System.Diagnostics;
using System.IO;

namespace Manager.Classes
{
    /// <summary>How a version requirement such as '>= 1.5' compares.</summary>
    internal enum VersionComparison
    {
        Equal,
        Larger,
        LargerOrEqual,
        Lower,
        LowerOrEqual
    }

    /// <summary>Version comparison for file versions, dependency requirements ('>= 1.5') and the update check.</summary>
    internal static class VersionHelper
    {

        /// <summary>Checks the file version of <paramref name="filePath"/>. True when there is no requirement or no such file.</summary>
        /// <param name="requirement">A version with an optional '=', '==', '&gt;', '&gt;=', '&lt;' or '&lt;=' in front.</param>
        public static bool DoesFileMeetRequirement(string filePath, string requirement)
        {
            if (string.IsNullOrWhiteSpace(requirement) || !File.Exists(filePath))
                return true;

            return MeetsRequirement(FileVersionInfo.GetVersionInfo(filePath).FileVersion, requirement);
        }
        public static bool MeetsRequirement(string version, string requirement)
        {
            int comparison = CompareVersions(version, requirement.Trim().TrimStart('=', '<', '>'));

            switch (GetComparison(requirement))
            {
                case VersionComparison.Larger:
                    return comparison > 0;
                case VersionComparison.LargerOrEqual:
                    return comparison >= 0;
                case VersionComparison.Lower:
                    return comparison < 0;
                case VersionComparison.LowerOrEqual:
                    return comparison <= 0;
                default:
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
        /// <summary>True when <paramref name="text"/> starts with a version number.</summary>
        public static bool IsVersion(string text)
        {
            return ParseVersionParts(text) != null;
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
        private static VersionComparison GetComparison(string requirement)
        {
            requirement = requirement.Trim();
            string operators = requirement.Substring(0, requirement.Length - requirement.TrimStart('=', '<', '>').Length);

            bool orEqual = operators.Contains("=");
            if (operators.Contains("<"))
                return orEqual ? VersionComparison.LowerOrEqual : VersionComparison.Lower;
            if (operators.Contains(">"))
                return orEqual ? VersionComparison.LargerOrEqual : VersionComparison.Larger;

            return VersionComparison.Equal;
        }

    }
}
