using System;
using Manager.Scripts;
using Newtonsoft.Json;
using Xunit;

namespace Manager.Tests
{
    public class ScriptConfigTests
    {
        /// <summary>The names are those in Documentation/Developer/ScriptConfig.md, which scripts already use.</summary>
        [Fact]
        public void DocumentedFile_IsRead()
        {
            ScriptConfig config = JsonConvert.DeserializeObject<ScriptConfig>(@"{
                ""ForceNoAbort"": true,
                ""IVLauncherWorkshopID"": ""11111111-2222-3333-4444-555555555555"",
                ""Dependencies"": [{ ""FileName"": ""Library.dll"", ""SpecificVersion"": ""<= 1.9"", ""DownloadURL"": ""https://example.com/Library.dll"" }],
                ""IncompatibleMods"": [ ""OtherMod.ivsdk.dll"" ]
            }");

            Assert.True(config.ForceNoAbort);
            Assert.Equal(new Guid("11111111-2222-3333-4444-555555555555"), config.IVLauncherWorkshopID);
            Assert.Equal(new[] { "OtherMod.ivsdk.dll" }, config.IncompatibleMods);

            ScriptDependencyInfo dependency = Assert.Single(config.Dependencies);
            Assert.Equal("Library.dll, Version: <= 1.9", dependency.ToString());
            Assert.Equal("https://example.com/Library.dll", dependency.DownloadURL);
            Assert.Equal(Guid.Empty, dependency.IVLauncherWorkshopID);
        }

        [Fact]
        public void EmptyFile_AsksForNothing()
        {
            ScriptConfig config = JsonConvert.DeserializeObject<ScriptConfig>("{}");

            Assert.False(config.ForceNoAbort);
            Assert.Null(config.Dependencies);
            Assert.Null(config.IncompatibleMods);
        }
    }
}
