using Xunit;

using Manager.UI.ConsoleCommands;

namespace Manager.Tests
{
    public class CoordinateParserTests
    {
        [Theory]
        [InlineData("12.5", 12.5f)]
        [InlineData("-3,", -3f)]
        [InlineData("1e2", 100f)]
        public void Number_IsReadWithADecimalPoint(string text, float expected)
        {
            Assert.True(CoordinateParser.TryParse(text, out float value));
            Assert.Equal(expected, value);
        }

        [Theory]
        [InlineData("")]
        [InlineData("x")]
        [InlineData("1,5")]
        [InlineData("NaN")] // the player would be nowhere
        [InlineData("Infinity")]
        public void AnythingElse_IsRefused(string text)
        {
            Assert.False(CoordinateParser.TryParse(text, out _));
        }
    }
}
