using System;
using System.Threading;
using Manager.Classes.Threading;
using Xunit;

namespace Manager.Tests
{
    public class NetThreadTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private sealed class CountingThread : NetThread
        {
            public int Startups;
            public int Ticks;
            public int Ends;
            public Action TickAction;

            public CountingThread() : base(ThreadType.GenericThread) { }

            public override void OnStartup() => Interlocked.Increment(ref Startups);
            public override void OnTick()
            {
                Interlocked.Increment(ref Ticks);
                TickAction?.Invoke();
            }
            public override void OnEnd() => Interlocked.Increment(ref Ends);
        }

        private static CountingThread LaunchAndWaitForLoop()
        {
            CountingThread thread = new CountingThread();
            thread.SetThreadName("test-" + Guid.NewGuid());
            thread.Launch();
            Assert.True(SpinWait.SpinUntil(() => thread.IsInLoop, Timeout));
            return thread;
        }

        [Fact]
        public void UnstartedThread_ReportsAliveButNotInLoop()
        {
            CountingThread thread = new CountingThread();

            Assert.True(thread.IsThreadAlive);
            Assert.False(thread.IsInLoop);
            Assert.Equal("NULL", thread.ThreadName);
            Assert.Equal(ThreadType.GenericThread, thread.Type);
            thread.Dispose();
        }

        [Fact]
        public void TickNow_RunsExactlyOneTick()
        {
            CountingThread thread = LaunchAndWaitForLoop();

            Assert.Equal(1, thread.Startups);
            Assert.Equal(0, thread.Ticks);

            thread.TickNow();
            Assert.Equal(1, thread.Ticks);

            thread.TickNow();
            Assert.Equal(2, thread.Ticks);

            thread.TryShutdown();
            thread.TickNow();
            Assert.True(SpinWait.SpinUntil(() => !thread.IsInLoop, Timeout));
            Assert.Equal(1, thread.Ends);
            thread.Dispose();
        }

        [Fact]
        public void Dispatcher_RunsQueuedWorkOnTheThreadBeforeTheTick()
        {
            CountingThread thread = LaunchAndWaitForLoop();
            int ranOn = 0;
            int ticksWhenRan = -1;

            Assert.True(thread.GetDispatcher().DispatchAndForget(() =>
            {
                ranOn = Thread.CurrentThread.ManagedThreadId;
                ticksWhenRan = thread.Ticks;
            }));
            thread.TickNow();

            Assert.Equal(thread.ThreadId, ranOn);
            Assert.Equal(0, ticksWhenRan);

            thread.TryShutdown();
            thread.TickNow();
            thread.Dispose();
        }

        [Fact]
        public void Dispatcher_ThrowingWork_IsLoggedAndTheThreadKeepsRunning()
        {
            CountingThread thread = LaunchAndWaitForLoop();
            string marker = Guid.NewGuid().ToString();

            thread.GetDispatcher().DispatchAndForget(() => throw new Exception(marker));
            thread.TickNow();

            Assert.True(Logger.Contains(marker));
            Assert.True(thread.IsRunning);

            thread.TickNow();
            Assert.Equal(2, thread.Ticks);

            thread.TryShutdown();
            thread.TickNow();
            thread.Dispose();
        }

        [Fact]
        public void ThrowingTick_EndsTheThreadAndLogs()
        {
            CountingThread thread = LaunchAndWaitForLoop();
            string marker = Guid.NewGuid().ToString();
            thread.TickAction = () => throw new InvalidOperationException(marker);

            thread.TickNow();

            Assert.True(SpinWait.SpinUntil(() => !thread.IsInLoop, Timeout));
            Assert.True(Logger.Contains(marker));
            Assert.Equal(0, thread.Ends);
            thread.Dispose();
        }

        [Fact]
        public void Launch_Twice_DoesNotThrow()
        {
            CountingThread thread = LaunchAndWaitForLoop();
            thread.Launch();

            thread.TryShutdown();
            thread.TickNow();
            thread.Dispose();
        }

        [Fact]
        public void DisposedThread_PropertiesAndShutdownAreSafe()
        {
            CountingThread thread = new CountingThread();
            thread.Dispose();

            Assert.True(thread.WasDisposed);
            Assert.False(thread.IsRunning);
            Assert.False(thread.IsThreadAlive);
            Assert.Equal(0, thread.ThreadId);
            Assert.Equal("NULL", thread.ThreadName);
            thread.SetThreadName("ignored");
            thread.TryShutdown();
            thread.ForceShutdown();
            thread.Launch();
        }

        [Fact]
        public void DisposeWhileTheThreadWaits_LetsItEndWithoutCrashing()
        {
            CountingThread thread = LaunchAndWaitForLoop();
            Thread underlying = null;
            thread.GetDispatcher().DispatchAndForget(() => underlying = Thread.CurrentThread);
            thread.TickNow();
            Assert.NotNull(underlying);

            // The thread is parked in ThreadWaitForContinue; disposing frees its wait handles.
            thread.Dispose();

            Assert.True(underlying.Join(Timeout));
        }
    }
}
