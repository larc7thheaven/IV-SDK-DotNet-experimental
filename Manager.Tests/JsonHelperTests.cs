using Newtonsoft.Json;
using Xunit;

namespace Manager.Tests
{
    public class JsonHelperTests
    {
        private class Sample
        {
            public string Name = "n";
            public int Secret = 5;
            public int Visible = 6;
        }

        [Fact]
        public void IgnorePropertiesResolver_SkipsOnlyTheNamedMembers()
        {
            JsonSerializerSettings settings = new JsonSerializerSettings()
            {
                ContractResolver = new JsonHelper.IgnorePropertiesResolver(new[] { "Secret" })
            };

            string json = JsonConvert.SerializeObject(new Sample(), settings);

            Assert.Equal("{\"Name\":\"n\",\"Visible\":6}", json);
        }

        [Fact]
        public void IgnorePropertiesResolver_WithNoNames_SerializesEverything()
        {
            JsonSerializerSettings settings = new JsonSerializerSettings()
            {
                ContractResolver = new JsonHelper.IgnorePropertiesResolver(new string[0])
            };

            Assert.Contains("\"Secret\":5", JsonConvert.SerializeObject(new Sample(), settings));
        }
    }
}
