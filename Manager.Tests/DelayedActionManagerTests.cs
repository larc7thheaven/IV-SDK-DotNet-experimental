using System;
using System.Collections.Generic;
using Manager.Classes.Tasks;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    // DelayedActionManager is static; xunit runs the tests of one class one after another.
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

        [Fact]
        public void Process_RunsOnlyDueActions_InTheOrderTheyWereAdded()
        {
            List<string> ran = new List<string>();
            DateTime past = DateTime.UtcNow.AddSeconds(-1);

            DelayedActionManager.StartDelayedAction(Guid.NewGuid(), null, past, (a, p) => ran.Add((string)p), "first");
            DelayedActionManager.StartDelayedAction(Guid.NewGuid(), null, DateTime.UtcNow.AddHours(1), (a, p) => ran.Add((string)p), "later");
            DelayedActionManager.StartDelayedAction(Guid.NewGuid(), null, past, (a, p) => ran.Add((string)p), "second");

            DelayedActionManager.Process();

            Assert.Equal(new[] { "first", "second" }, ran);
            Assert.Equal(1, DelayedActionManager.GetDelayedActionsCount());
        }

        [Fact]
        public void Process_PassesTheActionAndParameter()
        {
            Guid id = Guid.NewGuid();
            DelayedAction seen = null;
            object seenParameter = null;

            DelayedActionManager.StartDelayedAction(id, "purpose", DateTime.UtcNow.AddSeconds(-1), (a, p) => { seen = a; seenParameter = p; }, 7);
            DelayedActionManager.Process();

            Assert.Equal(id, seen.ID);
            Assert.Equal("purpose", seen.Purpose);
            Assert.Equal(7, seenParameter);
        }

        [Fact]
        public void Process_ThrowingAction_IsLoggedAndDoesNotStopTheOthers()
        {
            string marker = Guid.NewGuid().ToString();
            bool secondRan = false;
            DateTime past = DateTime.UtcNow.AddSeconds(-1);

            DelayedActionManager.StartDelayedAction(Guid.NewGuid(), marker, past, (a, p) => throw new Exception("fail"), null);
            DelayedActionManager.StartDelayedAction(Guid.NewGuid(), null, past, (a, p) => secondRan = true, null);
            DelayedActionManager.Process();

            Assert.True(secondRan);
            Assert.True(Logger.Contains(marker));
            Assert.Equal(0, DelayedActionManager.GetDelayedActionsCount());
        }

        [Fact]
        public void Process_ActionMayQueueAnotherAction()
        {
            bool innerRan = false;
            DelayedActionManager.StartDelayedAction(Guid.NewGuid(), null, DateTime.UtcNow.AddSeconds(-1), (a, p) =>
                DelayedActionManager.StartDelayedAction(Guid.NewGuid(), null, DateTime.UtcNow.AddSeconds(-1), (a2, p2) => innerRan = true, null), null);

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

            DelayedActionManager.StartDelayedAction(Guid.NewGuid(), null, DateTime.UtcNow, (a, p) => throw new Exception("must not run"), null);
            DelayedActionManager.Process();

            Assert.Equal(0, DelayedActionManager.GetDelayedActionsCount());
        }
    }
}
