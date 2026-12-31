using System;
using System.Linq;
using System.Text;

using Manager.Classes.Remote;

using Newtonsoft.Json;

using Xunit;

namespace Manager.Tests
{
    public class ApiPayloadTests
    {
        [Fact]
        public void FitItems_KeepsEverythingThatFits()
        {
            string json = ApiPayload.FitItems(new[] { "a", "b" }, 100, JsonConvert.SerializeObject, out int included);

            Assert.Equal(2, included);
            Assert.Equal("[\"a\",\"b\"]", json);
        }

        [Fact]
        public void FitItems_DropsFromTheEndAndCountsBytesNotCharacters()
        {
            string[] items = Enumerable.Repeat("üü", 10).ToArray(); // 4 bytes each, 7 with quotes and comma

            string json = ApiPayload.FitItems(items, 30, JsonConvert.SerializeObject, out int included);

            Assert.Equal(4, included);
            Assert.True(Encoding.UTF8.GetByteCount(json) <= 30);
            Assert.Equal(4, JsonConvert.DeserializeObject<string[]>(json).Length);
        }

        [Fact]
        public void FitItems_ReturnsAnEmptyListWhenNothingFits()
        {
            Assert.Equal("[]", ApiPayload.FitItems(new[] { new string('x', 50) }, 10, JsonConvert.SerializeObject, out int included));
            Assert.Equal(0, included);
        }

        [Fact]
        public void FitException_ShortensALargeOne()
        {
            string json = ApiPayload.FitException(new InvalidOperationException(new string('x', 5000)), 1217);

            Assert.True(Encoding.UTF8.GetByteCount(json) <= 1217);
            Assert.StartsWith("System.InvalidOperationException: xxx", JsonConvert.DeserializeObject<Exception>(json).Message);
        }

        [Fact]
        public void FitException_KeepsTheTypeNameOfASmallOne()
        {
            Assert.Contains("InvalidOperationException", ApiPayload.FitException(new InvalidOperationException("boom"), 1217));
        }
    }
}
