using System;
using System.Threading;

using Manager.Classes.Threading;
using Xunit;

namespace Manager.Tests
{
    public class DispatcherTests
    {
        private int ticks;

        private GenericThread Launch()
        {
            GenericThread thread = new GenericThread(() => ticks++);
            thread.Launch();
            Assert.True(SpinWait.SpinUntil(() => thread.IsInLoop, TimeSpan.FromSeconds(10)));
            return thread;
        }

        [Fact]
        public void QueuedWork_RunsOnTheThreadBeforeTheTick()
        {
            GenericThread thread = Launch();
            int ranOn = 0;
            int ticksWhenRan = -1;

            Assert.True(thread.GetDispatcher().DispatchAndForget(() =>
            {
                ranOn = Thread.CurrentThread.ManagedThreadId;
                ticksWhenRan = ticks;
            }));
            thread.TickNow();

            Assert.Equal(thread.ThreadID, ranOn);
            Assert.Equal(0, ticksWhenRan);

            thread.RequestShutdown();
            thread.TickNow();
            thread.Dispose();
        }

        [Fact]
        public void ThrowingWork_IsLoggedAndTheThreadKeepsRunning()
        {
            GenericThread thread = Launch();
            string marker = Guid.NewGuid().ToString();

            thread.GetDispatcher().DispatchAndForget(() => throw new Exception(marker));
            thread.TickNow();

            Assert.True(Logger.Contains(marker));
            Assert.True(thread.IsRunning);

            thread.TickNow();
            Assert.Equal(2, ticks);

            thread.RequestShutdown();
            thread.TickNow();
            thread.Dispose();
        }
    }
}
