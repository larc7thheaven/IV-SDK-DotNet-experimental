using System;
using System.Collections.Generic;
using TestScript;
using Xunit;

namespace Manager.Tests
{
    public class DelayedCallingTests
    {
        private static readonly TimeSpan Due = TimeSpan.FromSeconds(-1);

        private readonly DelayedCalling calls = new DelayedCalling();
        private readonly List<string> log = new List<string>();

        private void Add(string name)
        {
            calls.Add(Due, "test", () => log.Add(name));
        }

        [Fact]
        public void Process_RunsDueCallsOnceInTheOrderTheyWereAdded()
        {
            Add("first");
            Add("second");

            calls.Process();
            calls.Process();

            Assert.Equal(new[] { "first", "second" }, log);
        }

        [Fact]
        public void Process_LeavesLaterCallsWaiting()
        {
            calls.Add(TimeSpan.FromHours(1), "test", () => log.Add("too early"));
            Add("due");

            calls.Process();

            Assert.Equal(new[] { "due" }, log);
        }

        [Fact]
        public void Process_CallAddedByACall_RunsTheNextTime()
        {
            calls.Add(Due, "test", () => Add("added"));

            calls.Process();
            Assert.Empty(log);

            calls.Process();
            Assert.Equal(new[] { "added" }, log);
        }

        [Fact]
        public void Process_ThrowingCall_IsReportedAndTheOthersRun()
        {
            string marker = Guid.NewGuid().ToString();
            calls.Add(Due, "the thrower", () => throw new Exception(marker));
            Add("other");

            calls.Process();

            Assert.Equal(new[] { "other" }, log);
            Assert.Contains(IVSDKDotNet.IVGame.Console.Errors, x => x.Contains("the thrower") && x.Contains(marker));
        }

        [Fact]
        public void ClearAll_DropsWaitingCalls()
        {
            Add("dropped");
            calls.ClearAll();
            calls.Add(Due, "test", null); // ignored

            calls.Process();

            Assert.Empty(log);
        }
    }
}
