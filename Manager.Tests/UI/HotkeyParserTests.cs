using System.Windows.Forms;
using Manager.UI.Input;
using Manager.UI;
using Xunit;

namespace Manager.Tests
{
    public class HotkeyParserTests
    {

        [Theory]
        [InlineData("F8", Keys.None, Keys.F8)]
        [InlineData("f8", Keys.None, Keys.F8)]
        [InlineData("Control+F10", Keys.Control, Keys.F10)]
        [InlineData("control+f10", Keys.Control, Keys.F10)]
        [InlineData("CONTROL + F10", Keys.Control, Keys.F10)]
        [InlineData("Control+Shift+F10", Keys.Control | Keys.Shift, Keys.F10)]
        [InlineData("Alt+Oemtilde", Keys.Alt, Keys.Oemtilde)]
        public void TryParse_ValidStrings(string keyString, Keys expectedModifiers, Keys expectedKey)
        {
            Assert.True(HotkeyParser.TryParse(keyString, out Keys modifiers, out Keys key));
            Assert.Equal(expectedModifiers, modifiers);
            Assert.Equal(expectedKey, key);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("NotAKey")]
        [InlineData("Control+")]
        [InlineData("Banana+F8")]       // unknown modifier must not fall back to plain F8
        [InlineData("ControlKey+F8")]   // ControlKey is a key, not a modifier flag
        [InlineData("F7+F8")]
        [InlineData("None")]
        public void TryParse_InvalidStrings(string keyString)
        {
            Assert.False(HotkeyParser.TryParse(keyString, out Keys modifiers, out Keys key));
            Assert.Equal(Keys.None, modifiers);
            Assert.Equal(Keys.None, key);
        }

        [Fact]
        public void IsMatch_WithModifier_NeedsExactlyThoseModifiers()
        {
            Assert.True(HotkeyParser.IsMatch("Control+F10", Keys.Control, Keys.F10));
            Assert.False(HotkeyParser.IsMatch("Control+F10", Keys.None, Keys.F10));
            Assert.False(HotkeyParser.IsMatch("Control+F10", Keys.Control | Keys.Shift, Keys.F10));
            Assert.False(HotkeyParser.IsMatch("Control+F10", Keys.Control, Keys.F9));
        }

        [Fact]
        public void IsMatch_WithoutModifier_MatchesTheKeyWhateverIsHeld()
        {
            Assert.True(HotkeyParser.IsMatch("F8", Keys.None, Keys.F8));
            Assert.True(HotkeyParser.IsMatch("F8", Keys.Control, Keys.F8));
            Assert.False(HotkeyParser.IsMatch("F8", Keys.None, Keys.F9));
        }

        [Fact]
        public void IsMatch_InvalidString_NeverMatches()
        {
            Assert.False(HotkeyParser.IsMatch("", Keys.None, Keys.None));
            Assert.False(HotkeyParser.IsMatch("Banana+F8", Keys.None, Keys.F8));
        }

    }
}
