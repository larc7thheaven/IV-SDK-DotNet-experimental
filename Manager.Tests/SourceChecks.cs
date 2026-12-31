using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Manager.Tests
{
    /// <summary>
    /// Looks through the source code for mistakes that were found and fixed before, so they do not come back.
    /// </summary>
    public class SourceChecks
    {
        private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile()), ".."));

        // Not written for this project
        private static readonly string[] ForeignCode = { "/Riptide/", "/ImGui/", "/INI.h", "/bin/", "/obj/" };

        private static string ThisFile([CallerFilePath] string path = null) => path;

        private static IEnumerable<string> SourceFiles(string folder, params string[] extensions)
        {
            return Directory.EnumerateFiles(Path.Combine(Root, folder), "*", SearchOption.AllDirectories)
                .Select(x => x.Substring(Root.Length).Replace('\\', '/'))
                .Where(x => extensions.Contains(Path.GetExtension(x)) && !ForeignCode.Any(x.Contains));
        }

        private static void AssertNoLineMatches(IEnumerable<string> files, string pattern)
        {
            Regex regex = new Regex(pattern);
            List<string> found = new List<string>();
            int fileCount = 0;

            foreach (string file in files)
            {
                fileCount++;
                string[] lines = File.ReadAllLines(Root + file);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (regex.IsMatch(lines[i]))
                        found.Add(string.Format("{0}:{1}: {2}", file, i + 1, lines[i].Trim()));
                }
            }

            Assert.NotEqual(0, fileCount);
            Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
        }

        /// <summary>With a Turkish Windows, "I" becomes a dotless "i" and names no longer match. Use the Invariant variants.</summary>
        [Fact]
        public void NoCaseConversionThatDependsOnTheWindowsLanguage()
        {
            AssertNoLineMatches(SourceFiles("Manager", ".cs"), @"^(?!\s*//).*\.To(Lower|Upper)\(\)");
            AssertNoLineMatches(SourceFiles("IVSDKDotNetWrapper", ".cpp", ".h"), @"^(?!\s*//)[^/]*->To(Lower|Upper)\(\)");
        }

        /// <summary>Same for comparisons: pass StringComparison.Ordinal (or OrdinalIgnoreCase).</summary>
        [Fact]
        public void NoTextComparisonThatDependsOnTheWindowsLanguage()
        {
            AssertNoLineMatches(SourceFiles("Manager", ".cs"), @"\.(StartsWith|EndsWith)\([^,()]*\)");
            AssertNoLineMatches(SourceFiles("IVSDKDotNetWrapper", ".cpp", ".h"), @"->(StartsWith|EndsWith)\([^,()]*\)");
        }

        /// <summary>ImGui reads UTF-8, marshal_context writes the code page of the system. Use Utf8Context.</summary>
        [Fact]
        public void ImGuiTextIsUtf8()
        {
            AssertNoLineMatches(SourceFiles("IVSDKDotNetWrapper", ".cpp", ".h").Where(x => x.Contains("/ImGui")), "marshal_context|marshal_as<");
        }

        [Fact]
        public void NoCommentedOutCode()
        {
            const string statement = @"^\s*//(?!/)\s*[\w:>.*&\[\]<\-]+(\s*=\s*.+|\(.*\)|\s+\w+)\s*;\s*$";
            AssertNoLineMatches(SourceFiles("Manager", ".cs"), statement);
            AssertNoLineMatches(SourceFiles("IVSDKDotNetWrapper", ".cpp", ".h"), statement);
        }

        /// <summary>A file that no project contains is not compiled, so nobody notices when it stops working.</summary>
        [Theory]
        [InlineData("Manager", "Manager.csproj", ".cs")]
        [InlineData("IVSDKDotNetWrapper", "IVSDKDotNetWrapper.vcxproj", ".cpp")]
        [InlineData("IVSDKDotNet", "IVSDKDotNet.vcxproj", ".cpp")]
        public void EverySourceFileIsInItsProject(string folder, string project, string extension)
        {
            string content = File.ReadAllText(Path.Combine(Root, folder, project)).Replace('\\', '/');
            string[] missing = SourceFiles(folder, extension)
                .Where(x => content.IndexOf("\"" + x.Substring(folder.Length + 2) + "\"", StringComparison.OrdinalIgnoreCase) < 0)
                .ToArray();

            Assert.True(missing.Length == 0, string.Join(Environment.NewLine, missing));
        }
    }
}
