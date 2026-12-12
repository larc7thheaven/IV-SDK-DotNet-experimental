using System;
using System.IO;

using Manager.Classes.Scripts;
using Xunit;

namespace Manager.Tests
{
    public class ScriptFileInfoTests : IDisposable
    {

        private readonly string dir;

        public ScriptFileInfoTests()
        {
            dir = Path.Combine(Path.GetTempPath(), "ScriptFileInfoTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }
        public void Dispose()
        {
            Directory.Delete(dir, true);
        }

        private ScriptFileInfo Parse(string fileName, out bool parsed)
        {
            string path = Path.Combine(dir, fileName);
            File.WriteAllText(path, string.Empty);

            ScriptFileInfo info = new ScriptFileInfo(path);
            parsed = info.Parse();
            return info;
        }

        [Theory]
        [InlineData("MyMod.ivsdk.dll", true, false, "MyMod")]
        [InlineData("MyMod.net.dll", false, true, "MyMod")]
        [InlineData("MyMod.NET.dll", false, true, "MyMod")]              // the file cache finds it (case-insensitive), so it must parse
        [InlineData("my.netcode.ivsdk.dll", true, false, "my.netcode")]  // ".net" inside the name is no SDK marker
        [InlineData("x.network.net.dll", false, true, "x.network")]      // only the suffix is removed
        public void Parse_UsesTheSdkSuffix(string fileName, bool ivsdk, bool shdn, string baseName)
        {
            ScriptFileInfo info = Parse(fileName, out bool parsed);

            Assert.True(parsed);
            Assert.Equal(ivsdk, info.IsIVSDKDotNetScript);
            Assert.Equal(shdn, info.IsScriptHookDotNetScript);
            Assert.Equal(fileName, info.FileName);
            Assert.Equal(baseName, info.FileNameWithoutExtension);
        }

        [Theory]
        [InlineData("Library.dll")]
        [InlineData("my.net.helper.dll")] // marker not at the end
        public void Parse_RejectsFilesWithoutSuffix(string fileName)
        {
            Parse(fileName, out bool parsed);
            Assert.False(parsed);
        }

        [Fact]
        public void Parse_RejectsMissingFile()
        {
            Assert.False(new ScriptFileInfo(Path.Combine(dir, "missing.ivsdk.dll")).Parse());
        }

        [Fact]
        public void DoesStringMatchWithAnyFileName_MatchesNameWithAndWithoutExtension()
        {
            ScriptFileInfo info = Parse("MyMod.ivsdk.dll", out _);

            Assert.True(info.DoesStringMatchWithAnyFileName("MyMod"));
            Assert.True(info.DoesStringMatchWithAnyFileName("MyMod.ivsdk.dll"));
            Assert.False(info.DoesStringMatchWithAnyFileName("mymod"));
            Assert.True(info.DoesStringMatchWithAnyFileName("mymod", makeLowercase: true));
            Assert.True(info.DoesStringMatchWithAnyFileName("Mod", relaxedComparison: true));
            Assert.False(info.DoesStringMatchWithAnyFileName(null));
        }

    }
}
