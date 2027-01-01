using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using IVSDKDotNet.Internal;
using Manager.Classes.Threading;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    [Collection("ThreadManager")]
    public sealed class ThreadManagerTests : IDisposable
    {
        private static readonly UIntPtr MainContext = (UIntPtr)0x1000u;
        private static readonly UIntPtr OtherContext = (UIntPtr)0x2000u;

        public ThreadManagerTests()
        {
            ThreadManager.Init();
        }
        public void Dispose()
        {
            ThreadManager.Shutdown();
            TlsHelper.SetTlsContext(UIntPtr.Zero);
        }

        #region Thread local storage
        [Fact]
        public void CodeOnTheMainThreadContext_GetsItAndTheThreadGetsItsOwnBack()
        {
            BecomeMainThread();

            UIntPtr inside = UIntPtr.Zero, after = UIntPtr.Zero, afterError = UIntPtr.Zero;
            OnAnotherThread(() =>
            {
                TlsHelper.SetTlsContext(OtherContext);
                Assert.False(ThreadManager.IsCurrentThreadTheMainThread());

                ThreadManager.SetCurrentThreadTlsContextToMainThreadContextAndExecute(() => inside = TlsHelper.GetTlsContext());
                after = TlsHelper.GetTlsContext();

                Assert.Throws<InvalidOperationException>(() => ThreadManager.SetCurrentThreadTlsContextToMainThreadContextAndExecute(() => throw new InvalidOperationException("native")));
                afterError = TlsHelper.GetTlsContext();
            });

            Assert.Equal(MainContext, inside);
            Assert.Equal(OtherContext, after);
            Assert.Equal(OtherContext, afterError);
        }

        [Fact]
        public void StoredContext_IsRestored()
        {
            BecomeMainThread();

            UIntPtr changed = UIntPtr.Zero, restored = UIntPtr.Zero;
            OnAnotherThread(() =>
            {
                TlsHelper.SetTlsContext(OtherContext);
                ThreadManager.StoreCurrentThreadTlsContext();

                ThreadManager.ChangeTlsContextOfCurrentThreadToContextOfTargetThread(GameThread.MainThread);
                changed = TlsHelper.GetTlsContext();

                ThreadManager.RestoreTlsContextForCurrentThread();
                restored = TlsHelper.GetTlsContext();
            });

            Assert.Equal(MainContext, changed);
            Assert.Equal(OtherContext, restored);
        }

        [Fact]
        public void MainThread_KeepsItsIdAndGetsANewContext()
        {
            Assert.False(ThreadManager.IsMainThreadKnown());
            Assert.Throws<InvalidOperationException>(() => ThreadManager.SetCurrentThreadTlsContextToMainThreadContextAndExecute(() => { }));

            BecomeMainThread();
            Assert.True(ThreadManager.IsMainThreadKnown());
            Assert.True(ThreadManager.IsCurrentThreadTheMainThread());

            TlsHelper.SetTlsContext(OtherContext);
            ThreadManager.StoreGameThreadData(GameThread.MainThread);
            Assert.Equal(OtherContext, ThreadManager.GetGameThreadData(GameThread.MainThread).TlsContext);
            Assert.Null(ThreadManager.GetGameThreadData(GameThread.RenderThread));
        }
        #endregion

        #region Queues
        [Fact]
        public void QueuedActions_RunInOrderAndOneThatThrowsIsSkipped()
        {
            List<int> ran = new List<int>();
            ThreadManager.AddToMainThreadQueue(() => ran.Add(1));
            ThreadManager.AddToMainThreadQueue(() => throw new InvalidOperationException("action"));
            ThreadManager.AddToMainThreadQueue(() => ran.Add(2));
            ThreadManager.QueueScriptControl(() => ran.Add(3));
            Assert.Equal(3, ThreadManager.GetMainThreadActionQueueCount());

            ThreadManager.ProcessMainThread();
            Assert.Equal(new[] { 1, 2 }, ran);

            ThreadManager.ProcessScriptControlQueue();
            Assert.Equal(new[] { 1, 2, 3 }, ran);
        }

        [Fact]
        public void ActionQueuedByAnAction_RunsInTheNextFrame()
        {
            int runs = 0;
            void Again()
            {
                runs++;
                ThreadManager.AddToMainThreadQueue(Again);
            }
            ThreadManager.AddToMainThreadQueue(Again);

            ThreadManager.ProcessMainThread();
            Assert.Equal(1, runs);
            ThreadManager.ProcessMainThread();
            Assert.Equal(2, runs);
        }
        #endregion

        #region Threads
        [Fact]
        public void RegisteredThread_IsFoundUntilItEnded()
        {
            NetThread thread = Register();
            int id = thread.ThreadId;
            Assert.True(ThreadManager.TryGetThread(id, out NetThread found));
            Assert.Same(thread, found);
            Assert.False(ThreadManager.TryGetThread(-1, out _));

            ThreadManager.ProcessMainThread(); // Not launched yet, which is no reason to remove it
            Assert.Single(ThreadManager.GetActiveThreads());

            thread.Launch();
            Assert.True(ThreadManager.TryShutdownThread(id));
            Assert.True(SpinWait.SpinUntil(() =>
            {
                ThreadManager.ProcessMainThread();
                return ThreadManager.GetActiveThreads().Length == 0;
            }, 5000));

            Assert.True(thread.WasDisposed);
            Assert.False(ThreadManager.TryShutdownThread(id));
            Assert.False(ThreadManager.WaitInThread(id, 1));
        }

        [Fact]
        public void WithoutInit_OnlyRegisteringAThreadThrows()
        {
            ThreadManager.Shutdown();

            using (NetThread thread = new GenericThread(() => { }))
                Assert.Throws<InvalidOperationException>(() => ThreadManager.TryRegisterThread(thread, "Test"));

            ThreadManager.ProcessMainThread();
            ThreadManager.ProcessScriptControlQueue();
            ThreadManager.AddToMainThreadQueue(() => { });
            ThreadManager.StoreGameThreadData(GameThread.MainThread);
            Assert.Empty(ThreadManager.GetActiveThreads());
            Assert.Empty(ThreadManager.GetDataOfGameThreads());
            Assert.Equal(0, ThreadManager.GetMainThreadActionQueueCount());
            Assert.False(ThreadManager.IsMainThreadKnown());
        }
        #endregion

        #region Helpers
        private static NetThread Register()
        {
            NetThread thread = new GenericThread(() => { });
            Assert.True(ThreadManager.TryRegisterThread(thread, "Test"));
            return thread;
        }
        private static void BecomeMainThread()
        {
            TlsHelper.SetTlsContext(MainContext);
            ThreadManager.StoreGameThreadData(GameThread.MainThread);
        }
        private static void OnAnotherThread(Action action)
        {
            Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).GetAwaiter().GetResult();
        }
        #endregion
    }
}
