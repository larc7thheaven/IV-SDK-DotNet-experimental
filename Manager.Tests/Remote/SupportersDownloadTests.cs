using Manager.Classes.Downloads;
using Manager.Classes;
using Xunit;

namespace Manager.Tests
{
    public class SupportersDownloadTests
    {
        [Theory]
        [InlineData("[\"Ann\",\"Bob\"]", 2)]
        [InlineData("[]", 0)]
        [InlineData("null", 0)]
        [InlineData("", 0)]
        [InlineData("<html>", 0)]
        public void Parse_UnreadableListsAreEmpty(string json, int expectedCount)
        {
            Assert.Equal(expectedCount, SupportersDownload.Parse(json, 1).Count);
        }

        [Fact]
        public void BeforeTheDownload_AllTiersAreEmpty()
        {
            SupportersDownload download = new SupportersDownload();
            for (int tier = 1; tier <= 3; tier++)
                Assert.Empty(download.GetTier(tier));
        }
    }
}
