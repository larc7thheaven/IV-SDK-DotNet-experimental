using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

using Xunit;

using IVSDKDotNet;

namespace Manager.Tests
{
    /// <summary>
    /// The stand-ins for the wrapper have to behave like the original, or the tests check other rules than the user gets. NativeTests/Managed
    /// runs the same cases (NativeTests/Cases) on the wrapper.
    /// </summary>
    public class SharedCasesTests
    {
        public static IEnumerable<object[]> Read(string name) => ReadFile(name);

        private static IEnumerable<object[]> ReadFile(string name, [CallerFilePath] string thisFile = null)
        {
            string path = Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "NativeTests", "Cases", name);
            return File.ReadAllLines(path).Select(x => new object[] { x.Split('=')[0], x.Split('=')[1] });
        }

        [Theory]
        [MemberData(nameof(Read), "Booleans.txt")]
        public void GetBoolean(string text, string expected)
        {
            SettingsFile settings = new SettingsFile();
            settings.Values["A.Key"] = text;

            Assert.Equal(expected != "false", settings.GetBoolean("A", "Key", true));
            Assert.Equal(expected == "true", settings.GetBoolean("A", "Key", false));
        }

        [Theory]
        [MemberData(nameof(Read), "PhoneNumbers.txt")]
        public void CleanPhoneNumber(string number, string expected)
        {
            Assert.Equal(expected, IVSDKDotNet.Helper.CleanPhoneNumber(number));
        }
    }
}
