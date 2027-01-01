using System;
using System.Collections.Generic;

using Xunit;

using IVSDKDotNet;
using Manager.Common;

namespace Manager.Tests
{
    [Collection("Managers")] // the log is static
    public class GuardedStepsTests
    {
        [Fact]
        public void StepThatThrows_IsLoggedAndTheOthersRunInOrder()
        {
            List<int> ran = new List<int>();

            GuardedSteps.RunAll("testing",
                () => ran.Add(1),
                () => throw new InvalidOperationException("step 2 is broken"),
                () => ran.Add(3));

            Assert.Equal(new[] { 1, 3 }, ran);
            Assert.True(Logger.Contains("Error while testing!"));
            Assert.True(Logger.Contains("step 2 is broken"));
        }
    }
}
