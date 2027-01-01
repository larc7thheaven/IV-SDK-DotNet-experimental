using System;
using System.Threading;
using Manager.Tasks;
using Xunit;

namespace Manager.Tests
{
    [Collection("DelayedActionManager")] // ended tasks are queued there
    public class TaskManagerTests : IDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
        private readonly Guid owner = Guid.NewGuid();

        public TaskManagerTests()
        {
            DelayedActionManager.Init();
        }
        public void Dispose()
        {
            TaskManager.StopAll(Timeout);
            DelayedActionManager.Shutdown();
        }

        [Fact]
        public void StartTask_PassesTheResultOn()
        {
            object result = null;
            Guid id = TaskManager.StartTask(owner, () => 5, x => result = x);

            Assert.NotEqual(Guid.Empty, id);
            Assert.True(SpinWait.SpinUntil(() => result != null, Timeout));
            Assert.Equal(5, result);
        }

        [Fact]
        public void FailedTask_GoesToTheFaultHandlerInsteadOfTheContinuation()
        {
            Exception fault = null;
            bool continued = false;
            TaskManager.StartTask(owner, () => throw new InvalidOperationException("broken"), x => continued = true, ex => fault = ex);

            Assert.True(SpinWait.SpinUntil(() => fault != null, Timeout));
            Assert.Equal("broken", fault.Message);
            Assert.False(continued);
        }

        [Fact]
        public void CancelTasksOf_StopsOnlyTheTimersOfThatOwner()
        {
            Guid other = Guid.NewGuid();
            int ticks = 0, otherTicks = 0;
            TaskManager.StartTimer(owner, 1, () => Interlocked.Increment(ref ticks));
            TaskManager.StartTimer(other, 1, () => Interlocked.Increment(ref otherTicks));
            Assert.True(SpinWait.SpinUntil(() => ticks > 2 && otherTicks > 2, Timeout));
            Assert.Equal(1, TaskManager.GetActiveTasksCountOf(owner));

            TaskManager.CancelTasksOf(owner);
            int ticksAfterCancel = ticks, otherTicksAfterCancel = otherTicks;

            Assert.True(SpinWait.SpinUntil(() => otherTicks > otherTicksAfterCancel + 2, Timeout));
            Assert.InRange(ticks, ticksAfterCancel, ticksAfterCancel + 1); // one tick can have been in progress
        }

        [Fact]
        public void CancelTasksOf_Nobody_LeavesTheTimersOfTheManagerRunning()
        {
            int ticks = 0;
            TaskManager.StartTimer(Guid.Empty, 1, () => Interlocked.Increment(ref ticks));

            TaskManager.CancelTasksOf(Guid.Empty);

            int before = ticks;
            Assert.True(SpinWait.SpinUntil(() => ticks > before + 2, Timeout));
        }

        [Fact]
        public void StopAll_EndsEverything()
        {
            TaskManager.StartTimer(owner, 1, () => { });

            TaskManager.StopAll(Timeout);

            Assert.Equal(0, TaskManager.GetActiveTasksCount());
        }
    }
}
