using System.Globalization;
using System.Threading;
using IVSDKDotNet;
using Manager.Configuration;
using Xunit;

namespace Manager.Tests
{
    public class SettingTests
    {
        private float scale;
        private readonly Setting<float> setting;

        public SettingTests()
        {
            setting = new Setting<float>("Style", "Scale", 1.5f, () => scale, x => scale = x, (file, section, key, fallback) => file.GetFloat(section, key, fallback), "How big the text is.");
        }

        [Fact]
        public void MissingKey_GivesTheDefault()
        {
            scale = 9f;
            setting.Load(new SettingsFile());

            Assert.Equal(1.5f, scale);
        }

        [Fact]
        public void Store_CreatesTheKeyAndWritesTheSameInEveryLanguage()
        {
            CultureInfo old = Thread.CurrentThread.CurrentCulture;
            SettingsFile file = new SettingsFile();

            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); // writes 2,25
                setting.Value = 2.25f;
                setting.Store(file);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = old;
            }

            Assert.Equal("2.25", file.GetValue("Style", "Scale", null));

            setting.Reset();
            Assert.Equal(1.5f, scale);

            setting.Load(file);
            Assert.Equal(2.25f, scale);
        }
    }
}
