using Manager.Classes;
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
        [InlineData("1.5", "1.5", true)]
        [InlineData("1.6", "1.5", false)]
        [InlineData("1.5.0.0", "=1.5", true)]
        [InlineData("1.5", "==1.5", true)]
        [InlineData("1.5", ">1.5", false)]
        [InlineData("1.10", ">1.9", true)]
        [InlineData("1.5", ">=1.5", true)]
        [InlineData("1.4", ">= 1.5", false)]
        [InlineData("1.4", "<1.5", true)]
        [InlineData("1.5", "<1.5", false)]
        [InlineData("1.5", "<=1.5", true)]
        [InlineData("1.5", "  <= 1.5 ", true)]
        [InlineData("1.6", "<=1.5", false)]
        public void MeetsRequirement_UsesTheOperatorInFront(string version, string requirement, bool expected)
        {
            Assert.Equal(expected, VersionHelper.MeetsRequirement(version, requirement));
        }

        [Fact]
        public void DoesFileMeetRequirement_ReadsTheVersionOfTheFile()
        {
            string file = typeof(FactAttribute).Assembly.Location;

            Assert.True(VersionHelper.DoesFileMeetRequirement(file, ">=2.0"));
            Assert.False(VersionHelper.DoesFileMeetRequirement(file, ">=99.0"));
        }

        [Fact]
        public void DoesFileMeetRequirement_NoRequirementOrMissingFile_IsTrue()
        {
            Assert.True(VersionHelper.DoesFileMeetRequirement("does-not-exist.dll", ">=1.0"));
            Assert.True(VersionHelper.DoesFileMeetRequirement(typeof(VersionHelperTests).Assembly.Location, "  "));
        }

    }
}
