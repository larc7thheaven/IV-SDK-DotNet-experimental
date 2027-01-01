using System;
using System.Collections.Generic;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    [Collection("DelayedActionManager")] // static
    public class DelayedActionManagerTests : IDisposable
    {
        public DelayedActionManagerTests()
        {
            DelayedActionManager.Init();
        }

        public void Dispose()
        {
            DelayedActionManager.Shutdown();
        }

        private static readonly DateTime Past = DateTime.UtcNow.AddSeconds(-1);

        [Fact]
        public void Process_RunsOnlyDueActions_InTheOrderTheyWereAdded()
        {
            List<string> ran = new List<string>();

            DelayedActionManager.StartDelayedAction("test", Past, () => ran.Add("first"));
            DelayedActionManager.StartDelayedAction("test", DateTime.UtcNow.AddHours(1), () => ran.Add("later"));
            DelayedActionManager.StartDelayedAction("test", Past, () => ran.Add("second"));

            DelayedActionManager.Process();

            Assert.Equal(new[] { "first", "second" }, ran);
            Assert.Equal(1, DelayedActionManager.GetDelayedActionsCount());
        }

        [Fact]
        public void Process_ThrowingAction_IsLoggedAndDoesNotStopTheOthers()
        {
            string marker = Guid.NewGuid().ToString();
            bool secondRan = false;

            DelayedActionManager.StartDelayedAction(marker, Past, () => throw new Exception("fail"));
            DelayedActionManager.StartDelayedAction("test", Past, () => secondRan = true);
            DelayedActionManager.Process();

            Assert.True(secondRan);
            Assert.True(Logger.Contains(marker));
            Assert.Equal(0, DelayedActionManager.GetDelayedActionsCount());
        }

        [Fact]
        public void Process_ActionMayQueueAnotherAction()
        {
            bool innerRan = false;
            DelayedActionManager.StartDelayedAction("outer", Past, () =>
                DelayedActionManager.StartDelayedAction("inner", Past, () => innerRan = true));

            DelayedActionManager.Process();
            Assert.False(innerRan);
            Assert.Equal(1, DelayedActionManager.GetDelayedActionsCount());

            DelayedActionManager.Process();
            Assert.True(innerRan);
        }

        [Fact]
        public void AfterShutdown_StartIsIgnored_AndProcessDoesNothing()
        {
            DelayedActionManager.Shutdown();

            DelayedActionManager.StartDelayedAction("test", Past, () => throw new Exception("must not run"));
            DelayedActionManager.Process();

            Assert.Equal(0, DelayedActionManager.GetDelayedActionsCount());
        }
    }
}
