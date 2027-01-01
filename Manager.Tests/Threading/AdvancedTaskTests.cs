using System;
using System.Threading;
using System.Threading.Tasks;
using Manager.Classes.Tasks;
using Xunit;

namespace Manager.Tests
{
    public class AdvancedTaskTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private static async Task<T> Within<T>(Task<T> task)
        {
            Task finished = await Task.WhenAny(task, Task.Delay(Timeout));
            Assert.Same(task, finished);
            return await task;
        }
        private static async Task Within(Task task)
        {
            Task finished = await Task.WhenAny(task, Task.Delay(Timeout));
            Assert.Same(task, finished);
            await task;
        }

        private static AdvancedTask NewTask(Action<Exception> faultHandler = null)
        {
            return new AdvancedTask(Guid.NewGuid(), Guid.NewGuid(), 10, faultHandler);
        }

        [Fact]
        public async Task Start_PassesResultToContinuation()
        {
            using (AdvancedTask task = NewTask())
            {
                TaskCompletionSource<(object Result, bool Succeeded)> done = new TaskCompletionSource<(object, bool)>();

                Assert.True(task.Start(TaskCreationOptions.None, () => 42, (result, succeeded) => done.SetResult((result, succeeded))));
                (object Result, bool Succeeded) data = await Within(done.Task);

                Assert.True(data.Succeeded);
                Assert.Equal(42, data.Result);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-500)]
        public void TimerInterval_IsAtLeastOne(int interval)
        {
            using (AdvancedTask task = new AdvancedTask(Guid.NewGuid(), Guid.NewGuid(), interval, null))
            {
                Assert.Equal(1, task.TimerInterval);
            }
        }

        [Fact]
        public void Start_Twice_ReturnsFalse()
        {
            using (AdvancedTask task = NewTask())
            {
                Assert.True(task.Start(TaskCreationOptions.None, () => null, null));
                Assert.False(task.Start(TaskCreationOptions.None, () => null, null));
            }
        }

        [Fact]
        public void Start_AfterDispose_ReturnsFalse()
        {
            AdvancedTask task = NewTask();
            task.Dispose();

            Assert.False(task.Start(TaskCreationOptions.None, () => null, null));
            Assert.Null(task.Task);
        }

        [Fact]
        public async Task ThrowingFunction_GoesToFaultHandler_AndContinuationSeesFailure()
        {
            TaskCompletionSource<Exception> fault = new TaskCompletionSource<Exception>();
            TaskCompletionSource<(object Result, bool Succeeded)> done = new TaskCompletionSource<(object, bool)>();

            using (AdvancedTask task = NewTask(ex => fault.TrySetResult(ex)))
            {
                task.Start(TaskCreationOptions.None, () => throw new InvalidOperationException("boom"), (result, succeeded) => done.SetResult((result, succeeded)));

                Assert.Equal("boom", (await Within(fault.Task)).Message);

                (object Result, bool Succeeded) data = await Within(done.Task);
                Assert.False(data.Succeeded);
                Assert.Null(data.Result);
            }
        }

        [Fact]
        public async Task ThrowingContinuation_GoesToFaultHandler()
        {
            TaskCompletionSource<Exception> fault = new TaskCompletionSource<Exception>();

            using (AdvancedTask task = NewTask(ex => fault.TrySetResult(ex)))
            {
                task.Start(TaskCreationOptions.None, () => null, (result, succeeded) => throw new InvalidOperationException("continuation"));

                Assert.Equal("continuation", (await Within(fault.Task)).Message);
            }
        }

        [Fact]
        public void ReportFault_WithoutHandler_Logs()
        {
            using (AdvancedTask task = NewTask())
            {
                task.ReportFault(new Exception("logged-" + task.ID));
                Assert.True(Logger.Contains("logged-" + task.ID));
            }
        }

        [Fact]
        public void ReportFault_ThrowingHandler_LogsBoth()
        {
            using (AdvancedTask task = NewTask(ex => throw new Exception("handler-" + ex.Message)))
            {
                string marker = Guid.NewGuid().ToString();
                task.ReportFault(new Exception(marker));

                Assert.True(Logger.Contains("handler-" + marker));
                Assert.True(Logger.Contains("Task " + task.ID));
            }
        }

        [Fact]
        public async Task Wait_ReturnsEarlyOnCancellation()
        {
            using (AdvancedTask task = NewTask())
            {
                Task<bool> waiting = Task.Run(() => task.Wait(30000));
                await Task.Delay(50);

                Assert.True(task.RequestCancellation());
                Assert.True(await Within(waiting));
                Assert.True(task.IsCancellationRequested());
            }
        }

        [Fact]
        public void Wait_TimesOutWithoutCancellation()
        {
            using (AdvancedTask task = NewTask())
            {
                Assert.False(task.Wait(10));
            }
        }

        [Fact]
        public void Disposed_TaskRefusesCancellationAndWait()
        {
            AdvancedTask task = NewTask();
            task.Dispose();
            task.Dispose(); // idempotent

            Assert.True(task.IsDisposed);
            Assert.False(task.RequestCancellation());
            Assert.True(task.IsCancellationRequested()); // a loop that checks this must end
            Assert.False(task.Wait(10));
        }

        [Fact]
        public async Task RunTimer_TicksUntilCancelled_AndSkipsWhilePaused()
        {
            using (AdvancedTask task = NewTask())
            {
                int ticks = 0;
                task.TimerInterval = 1;
                task.Start(TaskCreationOptions.LongRunning, () => { task.RunTimer(() => Interlocked.Increment(ref ticks)); return null; }, null);

                SpinWait.SpinUntil(() => Volatile.Read(ref ticks) >= 3, Timeout);
                Assert.True(Volatile.Read(ref ticks) >= 3);

                task.PauseTimer = true;
                await Task.Delay(50); // let a tick in progress finish
                int paused = Volatile.Read(ref ticks);
                await Task.Delay(100);
                Assert.Equal(paused, Volatile.Read(ref ticks));

                task.RequestCancellation();
                await Within(task.Task);
            }
        }

        [Fact]
        public async Task RunTimer_ThrowingTick_StopsTimerAndReportsFault()
        {
            TaskCompletionSource<Exception> fault = new TaskCompletionSource<Exception>();

            using (AdvancedTask task = NewTask(ex => fault.TrySetResult(ex)))
            {
                task.TimerInterval = 1;
                task.Start(TaskCreationOptions.LongRunning, () => { task.RunTimer(() => throw new InvalidOperationException("tick")); return null; }, null);

                Assert.Equal("tick", (await Within(fault.Task)).Message);
                await Within(task.Task);
            }
        }
    }
}
