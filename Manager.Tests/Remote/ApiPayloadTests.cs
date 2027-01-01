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
        [Theory]
        [InlineData(5L, typeof(int), 5)]
        [InlineData(-1L, typeof(uint), uint.MaxValue)]
        [InlineData(4294967295L, typeof(int), -1)]
        [InlineData(1.5d, typeof(float), 1.5f)]
        [InlineData(3L, typeof(float), 3f)]
        [InlineData(1L, typeof(bool), true)]
        public void TryConvertNumber_ConvertsJsonNumbers(object value, Type target, object expected)
        {
            Assert.True(ApiPayload.TryConvertNumber(value, target, out object converted));
            Assert.Equal(expected, converted);
            Assert.IsType(target, converted);
        }

        [Theory]
        [InlineData("5", typeof(int))]
        [InlineData(5L, typeof(string))]
        [InlineData(5L, null)]
        [InlineData(long.MaxValue, typeof(int))]
        public void TryConvertNumber_LeavesOtherValuesAlone(object value, Type target)
        {
            Assert.False(ApiPayload.TryConvertNumber(value, target, out object converted));
            Assert.Equal(value, converted);
        }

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
