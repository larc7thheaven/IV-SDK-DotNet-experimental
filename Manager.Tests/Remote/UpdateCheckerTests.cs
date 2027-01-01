using Manager.Classes.Downloads;
using Manager.Classes;
using Xunit;

namespace Manager.Tests
{
    public class UpdateCheckerTests
    {
        [Theory]
        [InlineData("1.9.1.0", "1.10\r\n", "1.10")]
        [InlineData("1.9.1.0", "1.9.1", null)]
        [InlineData("1.9.1.0", "1.8", null)]
        public void Compare_ReportsOnlyNewerVersions(string current, string downloaded, string expected)
        {
            UpdateChecker.VersionCheckInfo info = UpdateChecker.Compare(current, downloaded, true);

            Assert.Equal(expected, info.NewVersion);
            Assert.Equal(expected != null, info.NewVersionAvailable);
            Assert.True(info.IsSilentCheck);
        }

        [Theory]
        [InlineData("1.9.1.0", true)]
        [InlineData("1.10\r\n", true)]
        [InlineData("<html>Please log in</html>", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void IsVersion_RefusesADownloadThatIsNoVersion(string downloaded, bool expected)
        {
            Assert.Equal(expected, VersionHelper.IsVersion(downloaded));
        }

        [Fact]
        public void InvalidUrl_RaisesTheFailedEvent()
        {
            UpdateChecker checker = new UpdateChecker("1.0", "not a url");
            bool failed = false;
            checker.VersionCheckFailed += e => failed = true;

            checker.CheckForUpdates(true);

            Assert.True(failed);
        }
    }
}
