using System;
using System.Linq;

using Manager.Classes;
using Xunit;

namespace Manager.Tests
{
    public class PerFrameErrorLogTests
    {
        [Fact]
        public void OnlyTheFirstErrorsAndEvery600th_AreLogged()
        {
            string what = "Test " + Guid.NewGuid();
            PerFrameErrorLog log = new PerFrameErrorLog();

            for (int i = 0; i < 1200; i++)
                log.Log(what, new InvalidOperationException("reason"));

            string[] messages = Logger.Messages.Where(x => x.Contains(what)).ToArray();
            Assert.Equal(7, messages.Length);
            Assert.Contains("(occurrence 1200)", messages.Last());
            Assert.Contains("reason", messages.Last());
        }
    }
}
