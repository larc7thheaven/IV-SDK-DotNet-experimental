using System;
using Manager.UI.ManagerTabs;
using Xunit;

namespace Manager.Tests
{
    public class LoadTimeTextTests
    {
        [Theory]
        [InlineData(0, "0 Second(s)")]
        [InlineData(59, "59 Second(s)")]
        [InlineData(60, "1 Minute(s)")]
        [InlineData(3599, "59 Minute(s)")]
        [InlineData(3600, "1 Hour(s)")]
        public void UsesTheLargestFittingUnit(int seconds, string expected)
        {
            DateTime loaded = new DateTime(2020, 1, 1);
            Assert.Contains(expected, LoadTimeText.Format("Script", loaded, loaded.AddSeconds(seconds)));
        }
    }
}
