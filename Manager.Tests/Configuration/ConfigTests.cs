using IVSDKDotNet;
using Manager.Configuration;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // the settings are static
    public class ConfigTests
    {
        private static SettingsFile Ini(params string[] sectionKeyValue)
        {
            SettingsFile file = new SettingsFile();
            for (int i = 0; i < sectionKeyValue.Length; i += 3)
            {
                file.AddSection(sectionKeyValue[i]);
                file.AddKeyToSection(sectionKeyValue[i], sectionKeyValue[i + 1]);
                file.SetValue(sectionKeyValue[i], sectionKeyValue[i + 1], sectionKeyValue[i + 2]);
            }
            return file;
        }

        [Fact]
        public void EmptyFile_GivesTheDefaults()
        {
            Config.ApplySettings(new SettingsFile());

            Assert.True(Config.AllowPluginLoading);
            Assert.Equal("F4", Config.OpenConsoleKey);
            Assert.Equal(1f, Config.GlobalFontScale);
            Assert.Equal(57315, Config.ServerPort);
            Assert.False(Config.AllowRemoteConnections);
            Assert.False(Config.AllowNonLocalRemoteConnections);
            Assert.Equal(string.Empty, Config.RemoteAccessKey);
        }

        [Fact]
        public void SavedSettings_AreReadBack()
        {
            SettingsFile file = new SettingsFile(); // also without any section, like the config.ini of an older version
            Config.ApplySettings(file);
            Config.GlobalFontScale = 1.25f;
            Config.ReloadScriptsKey = "F9";
            Config.ServerPort = 1234;
            Config.ShowNotifications = false;

            Assert.True(Config.SaveSettings());
            Assert.Equal("1.25", file.Values["Style.GlobalFontScale"]);

            Config.RestoreDefaults();
            Assert.True(Config.ShowNotifications);

            Config.ApplySettings(file);
            Assert.Equal(1.25f, Config.GlobalFontScale);
            Assert.Equal("F9", Config.ReloadScriptsKey);
            Assert.Equal(1234, Config.ServerPort);
            Assert.False(Config.ShowNotifications);
        }

        [Fact]
        public void DebugSwitches_AreNotSaved()
        {
            SettingsFile file = Ini("DEBUG", "DisableScriptLoadOnStartup", "true");
            Config.ApplySettings(file);
            Assert.True(Config.DisableScriptLoadOnStartup);

            Config.SaveSettings();
            Assert.Single(file.Values.Keys, x => x.StartsWith("DEBUG.", System.StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("70000")]
        [InlineData("-1")]
        public void PortOutOfRange_GivesTheDefault(string port)
        {
            Config.ApplySettings(Ini("API", "PortOverride", port));
            Assert.Equal(57315, Config.ServerPort);
        }

        [Fact]
        public void FailedSave_IsReported()
        {
            Config.ApplySettings(new SettingsFile() { CanSave = false });
            Assert.False(Config.SaveSettings());
        }

        [Theory]
        [InlineData(0f, 1f)]
        [InlineData(-2f, 1f)]
        [InlineData(float.NaN, 1f)]
        [InlineData(100f, 1f)]
        [InlineData(1.5f, 1.5f)]
        public void UnreadableFontScale_IsNotUsed(float scale, float expected)
        {
            Config.GlobalFontScale = scale;
            Assert.Equal(expected, Config.GetUsableFontScale());
        }
    }
}
