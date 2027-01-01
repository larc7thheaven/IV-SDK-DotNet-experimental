using System;

using Manager.UI;
using Manager.UI.ImGuiHelpers;
using Xunit;

namespace Manager.Tests
{
    public class ImTextTests
    {

        // ImGuiIV.Text and friends run String.Format(text, noArgs) and then printf; this replays both steps
        private static string RenderFormatted(string escaped)
        {
            string afterFormat = string.Format(escaped, Array.Empty<object>());
            return afterFormat.Replace("%%", "%"); // printf without arguments
        }

        [Theory]
        [InlineData("plain text")]
        [InlineData("Unexpected character '{' at line 1")]
        [InlineData("{\"json\": [1, 2]}")]
        [InlineData("100% done, %s %d")]
        [InlineData("C:\\Mods\\{x}\\100%.ivsdk.dll")]
        public void ForFormatted_SurvivesFormatAndPrintf(string text)
        {
            Assert.Equal(text, RenderFormatted(ImText.ForFormatted(text)));
        }

        [Theory]
        [InlineData("{0} {unclosed")]
        [InlineData("100% {done}")]
        public void ForUnformatted_SurvivesFormatAndKeepsPercent(string text)
        {
            Assert.Equal(text, string.Format(ImText.ForUnformatted(text), Array.Empty<object>()));
        }

        [Fact]
        public void Unescaped_BracesThrow()
        {
            // The failure the helper exists for
            Assert.Throws<FormatException>(() => string.Format("Unexpected '{' found", Array.Empty<object>()));
        }

        [Fact]
        public void Null_StaysNull()
        {
            Assert.Null(ImText.ForFormatted(null));
            Assert.Null(ImText.ForUnformatted(null));
        }

    }
}
