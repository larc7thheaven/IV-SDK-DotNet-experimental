using Manager;
using Xunit;

namespace Manager.Tests
{
    public class VersionHelperTests
    {

        [Theory]
        [InlineData("1.10", "1.9", 1)]       // numeric, not lexicographic
        [InlineData("1.9", "1.10", -1)]
        [InlineData("1.9", "1.9.0.0", 0)]    // missing parts count as 0
        [InlineData("2.0", "1.99.99", 1)]
        [InlineData("1.2.3", "1.2.3", 0)]
        [InlineData("1.2.3.4 (built by: foo)", "1.2.3.4", 0)] // file version suffix is ignored
        [InlineData(" 1.5 ", "1.5", 0)]
        public void CompareVersions_ComparesNumerically(string a, string b, int expectedSign)
        {
            Assert.Equal(expectedSign, System.Math.Sign(VersionHelper.CompareVersions(a, b)));
        }

        [Fact]
        public void CompareVersions_FallsBackToOrdinalWhenNotNumeric()
        {
            Assert.Equal(0, VersionHelper.CompareVersions("abc", "abc"));
            Assert.NotEqual(0, VersionHelper.CompareVersions("abc", "1.0"));
            Assert.Equal(0, VersionHelper.CompareVersions(null, null));
        }

        [Fact]
        public void CompareVersions_PartTooLargeForInt_FallsBackInsteadOfThrowing()
        {
            Assert.Equal(0, VersionHelper.CompareVersions("99999999999.1", "99999999999.1"));
        }

        [Theory]
        [InlineData(">=1.5", FileVersionWildcards.LargerOrEqual)]
        [InlineData("<=1.5", FileVersionWildcards.LowerOrEqual)]
        [InlineData(">1.5", FileVersionWildcards.Larger)]
        [InlineData("<1.5", FileVersionWildcards.Lower)]
        [InlineData("==1.5", FileVersionWildcards.Equal)]
        [InlineData("=1.5", FileVersionWildcards.Equal)]
        [InlineData("1.5", FileVersionWildcards.None)]
        [InlineData("", FileVersionWildcards.None)]
        [InlineData(null, FileVersionWildcards.None)]
        public void GetWildcardsFromVersion_ReadsThePrefix(string version, FileVersionWildcards expected)
        {
            Assert.Equal(expected, VersionHelper.GetWildcardsFromVersion(version));
        }

        [Fact]
        public void DoesFileVersionMatch_NoRequirementOrMissingFile_IsTrue()
        {
            Assert.True(VersionHelper.DoesFileVersionMatchGivenVersionWithWildcards("does-not-exist.dll", ">=1.0"));
            Assert.True(VersionHelper.DoesFileVersionMatchGivenVersionWithWildcards(typeof(VersionHelperTests).Assembly.Location, "  "));
        }

    }
}
