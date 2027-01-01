using IVSDKDotNet.Attributes;
using Manager.Classes.Scripts;
using Xunit;

namespace Manager.Tests
{
    public class ScriptJsonTests
    {
        private class Settings
        {
            public string Name;
            public int Count;
            [ExcludeFromJsonSerialization] public string Secret;
        }
        private class Endless
        {
            public Endless Self;
        }

        [Fact]
        public void Serialize_LeavesOutExcludedFields()
        {
            string json = ScriptJson.Serialize(new Settings() { Name = "a", Count = 2, Secret = "hidden" }, false);

            Assert.Equal("{\"Name\":\"a\",\"Count\":2}", json);
        }

        [Fact]
        public void Serialize_WithFormatting_UsesSeveralLines()
        {
            Assert.Contains("\n", ScriptJson.Serialize(new Settings(), true));
        }

        [Fact]
        public void Serialize_WithoutAnObject_GivesAnEmptyString()
        {
            Assert.Equal(string.Empty, ScriptJson.Serialize(null, false));
        }

        [Fact]
        public void Serialize_ObjectThatContainsItself_IsLoggedAndGivesAnEmptyString()
        {
            Endless endless = new Endless();
            endless.Self = endless;

            Assert.Equal(string.Empty, ScriptJson.Serialize(endless, false));
            Assert.True(Logger.Contains("Could not convert " + typeof(Endless).FullName));
        }

        [Fact]
        public void Deserialize_ReadsWhatSerializeWrote()
        {
            string json = ScriptJson.Serialize(new Settings() { Name = "ä", Count = -1 }, true);

            Settings settings = Assert.IsType<Settings>(ScriptJson.Deserialize(json, typeof(Settings)));

            Assert.Equal("ä", settings.Name);
            Assert.Equal(-1, settings.Count);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        [InlineData("{ broken")]
        [InlineData("{\"Count\":\"many\"}")]
        public void Deserialize_WithoutUsableJson_GivesNull(string json)
        {
            Assert.Null(ScriptJson.Deserialize(json, typeof(Settings)));
        }
    }
}
