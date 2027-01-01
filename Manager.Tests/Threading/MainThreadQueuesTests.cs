using System;
using System.Collections.Generic;

using Manager.Threading;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")] // static
    public sealed class MainThreadQueuesTests : IDisposable
    {
        public void Dispose()
        {
            MainThreadQueues.Clear();
        }

        [Fact]
        public void QueuedActions_RunInOrderAndOneThatThrowsIsSkipped()
        {
            List<int> ran = new List<int>();
            MainThreadQueues.QueueAction(() => ran.Add(1));
            MainThreadQueues.QueueAction(() => throw new InvalidOperationException("action"));
            MainThreadQueues.QueueAction(() => ran.Add(2));
            MainThreadQueues.QueueScriptControl(() => ran.Add(3));
            Assert.Equal(3, MainThreadQueues.PendingActionCount);

            MainThreadQueues.ProcessActions();
            Assert.Equal(new[] { 1, 2 }, ran);

            MainThreadQueues.ProcessScriptControl();
            Assert.Equal(new[] { 1, 2, 3 }, ran);
        }

        [Fact]
        public void ActionQueuedByAnAction_RunsInTheNextFrame()
        {
            int runs = 0;
            void Again()
            {
                runs++;
                MainThreadQueues.QueueAction(Again);
            }
            MainThreadQueues.QueueAction(Again);

            MainThreadQueues.ProcessActions();
            Assert.Equal(1, runs);
            MainThreadQueues.ProcessActions();
            Assert.Equal(2, runs);
        }

        [Fact]
        public void ClearedActions_DoNotRun()
        {
            int runs = 0;
            MainThreadQueues.QueueAction(() => runs++);
            MainThreadQueues.QueueScriptControl(() => runs++);

            MainThreadQueues.Clear();
            MainThreadQueues.ProcessActions();
            MainThreadQueues.ProcessScriptControl();

            Assert.Equal(0, runs);
        }
    }
}
