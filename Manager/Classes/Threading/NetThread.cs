using System;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace Manager.Classes.Threading
{

    // Modified version of the NetThread from the ScriptHookDotNet project made by HazardX
    // https://github.com/HazardX/gta4_scripthookdotnet

    public abstract class NetThread : IDisposable
    {

        #region Variables and Properties
        // Variables
        // Written by the thread itself and read by the main thread (TickNow, the dispatcher)
        private volatile bool wasDisposed;
        private volatile bool isInLoop;
        private volatile bool isThreadAbleToTick;
        private volatile bool isCurrentlyWaiting;
        private volatile bool blockWait;
        private DateTime expectShutdownAt;
        private DateTime waitUntil;
        private ThreadType type;

        // Thread stuff
        private Thread theThread;
        private AutoResetEvent threadRunFlag;
        private ManualResetEvent threadStopFlag;
        private Dispatcher dispatcher;

        private CancellationTokenSource cancellationTokenSource;
        private CancellationToken cancellationToken;

        // Properties
        public bool WasDisposed
        {
            get => wasDisposed;
            private set => wasDisposed = value;
        }

        /// <summary>
        /// Gets the time the thread is expected to shut down.
        /// </summary>
        public DateTime ExpectShutdownAt
        {
            get => expectShutdownAt;
            private set => expectShutdownAt = value;
        }

        /// <summary>
        /// Gets if the underlying thread is alive and if no shutdown was requested.
        /// </summary>
        public bool IsRunning
        {
            get
            {
                Thread thread = theThread;
                return thread != null && thread.IsAlive && !WasShutdownRequested;
            }
        }

        public bool IsInLoop
        {
            get => isInLoop;
            private set => isInLoop = value;
        }
        public bool IsThreadAbleToTick
        {
            get => isThreadAbleToTick;
            private set => isThreadAbleToTick = value;
        }

        public bool IsCurrentlyWaiting
        {
            get => isCurrentlyWaiting;
            private set => isCurrentlyWaiting = value;
        }
        public bool BlockWait
        {
            get => blockWait;
            set => blockWait = value;
        }

        /// <summary>
        /// Gets if a shut down was requested for this thread.
        /// </summary>
        public bool WasShutdownRequested
        {
            get => cancellationToken.IsCancellationRequested;
        }

        /// <summary>
        /// Gets the unique ID of this managed thread.
        /// </summary>
        public int ThreadId
        {
            get
            {
                Thread thread = theThread;
                if (thread == null)
                    return 0;

                return thread.ManagedThreadId;
            }
        }

        /// <summary>
        /// Gets if the underlying thread is alive.
        /// </summary>
        public bool IsThreadAlive
        {
            get
            {
                Thread thread = theThread;
                if (WasDisposed || thread == null)
                    return false;
                if (IsUnstarted(thread.ThreadState))
                    return !WasShutdownRequested; // there is nothing to wait for

                return thread.IsAlive;
            }
        }

        /// <summary>
        /// Gets the name of this thread.
        /// </summary>
        public string ThreadName
        {
            get
            {
                string name = theThread?.Name;

                if (string.IsNullOrEmpty(name))
                    return "NULL";

                return name;
            }
        }

        /// <summary>
        /// Gets the type of this thread.
        /// </summary>
        public ThreadType Type
        {
            get => type;
            private set => type = value;
        }

        /// <summary>
        /// Gets the state of the underlaying thread.
        /// </summary>
        public ThreadState ThreadState
        {
            get
            {
                Thread thread = theThread;
                if (thread == null)
                    return ThreadState.Aborted;

                return thread.ThreadState;
            }
        }
        #endregion

        // How long the game waits for a script constructor
        private const double StartupTimeoutSeconds = 120d;
        private DateTime constructionDeadline;

        #region Constructor
        public NetThread(ThreadType type)
        {
            IsInLoop = false;
            IsThreadAbleToTick = false;
            waitUntil = DateTime.MinValue;
            Type = type;

            theThread = new Thread(new ThreadStart(ThreadEntryPoint));
            theThread.IsBackground = true;

            threadRunFlag = new AutoResetEvent(false);
            threadStopFlag = new ManualResetEvent(false); // set while the thread is parked, and once it ended
            dispatcher = new Dispatcher(this);

            cancellationTokenSource = new CancellationTokenSource();
            cancellationToken = cancellationTokenSource.Token;
        }
        #endregion

        #region Methods
        /// <summary>
        /// Starts this thread.
        /// </summary>
        public void Launch()
        {
            if (WasDisposed || WasShutdownRequested || !IsUnstarted(ThreadState))
                return;

            constructionDeadline = DateTime.UtcNow.AddSeconds(StartupTimeoutSeconds);
            theThread.Start();
        }

        /// <summary>
        /// Tries to safely shut this thread down.
        /// </summary>
        public void TryShutdown()
        {
            CancellationTokenSource cts = cancellationTokenSource;
            if (cts == null || WasShutdownRequested || !IsThreadAlive)
                return;

            // First: once cancelled, the main thread forces a thread to end when this time is over
            ExpectShutdownAt = DateTime.UtcNow.AddSeconds(2.5d);
            cts.Cancel();
        }
        /// <summary>
        /// Forces the thread to shut down.
        /// </summary>
        /// <returns><see langword="true"/> if the thread ended. <see langword="false"/> if it could not be stopped.</returns>
        public bool ForceShutdown()
        {
            Thread thread = theThread;
            if (thread == null || !thread.IsAlive)
                return true;

            // Abort blocks its caller for as long as the thread is inside of a catch or finally block (a script can wait in
            // one), which would freeze the game. So another thread calls it, and this one only waits a moment for the end.
            Task.Run(() =>
            {
                try
                {
                    thread.Abort();
                }
                catch (Exception ex)
                {
                    Helper.WriteToDebugOutput(Priority.High, "Could not abort a thread. Details: {0}", ex);
                }
            });
            return thread.Join(250);
        }

        /// <summary>
        /// Disposes everything.
        /// </summary>
        public void Dispose()
        {
            if (WasDisposed)
                return;

            // A thread parked in ThreadWaitForContinue would otherwise block forever: disposing a wait handle
            // does not release a pending WaitOne. Waking it after theThread is cleared makes IsRunning false,
            // so the loop exits through OnEnd.
            theThread = null;
            try
            {
                cancellationTokenSource?.Cancel();
                threadRunFlag?.Set();
            }
            catch (ObjectDisposedException)
            {
            }
            if (threadRunFlag != null)
            {
                threadRunFlag.Dispose();
                threadRunFlag = null;
            }
            if (threadStopFlag != null)
            {
                threadStopFlag.Dispose();
                threadStopFlag = null;
            }
            if (dispatcher != null)
            {
                dispatcher = null;
            }
            if (cancellationTokenSource != null)
            {
                cancellationTokenSource.Dispose();
                cancellationTokenSource = null;
            }

            WasDisposed = true;
        }

        /// <summary>
        /// Waits in the thread.
        /// </summary>
        /// <param name="ms">The time to wait in milliseconds.</param>
        public void Wait(int ms)
        {
            if (!IsRunning)
                return;
            if (BlockWait)
                return;

            IsThreadAbleToTick = false;
            IsCurrentlyWaiting = true;

            if (ms <= 0)
                waitUntil = DateTime.MinValue;
            else
                waitUntil = DateTime.UtcNow.AddMilliseconds(ms);

            do
            {
                ThreadWaitForContinue();

                if (!IsRunning)
                    break;
            }
            while (DateTime.UtcNow < waitUntil);

            IsCurrentlyWaiting = false;
            IsThreadAbleToTick = true;
        }

        /// <summary>
        /// Allows the thread to do a tick.
        /// <para>This should only be called from the main thread.</para>
        /// </summary>
        /// <param name="waitForEnd">Sets if this should only return after the tick.</param>
        /// <param name="maximumStartupWait">How many milliseconds to wait for a thread that is still starting (or constructing its script).</param>
        public void TickNow(bool waitForEnd = true, int maximumStartupWait = int.MaxValue)
        {
            if (!IsInLoop)
                return;
            if (IsThreadAbleToTick)
                return;

            ThreadContinue(waitForEnd, maximumStartupWait);
        }

        /// <summary>
        /// Sets the name of this thread.
        /// <para>This is really only used for debugging purposes.</para>
        /// </summary>
        /// <param name="name">The name of the thread.</param>
        public void SetThreadName(string name)
        {
            Thread thread = theThread;
            if (string.IsNullOrEmpty(name) || thread == null)
                return;

            thread.Name = name;
        }

        private void ThreadBegin()
        {
            Helper.WriteToDebugOutput(Priority.Default, "Thread {0} ({1}) begins.", ThreadId, ThreadName);
            IsInLoop = true;
            IsThreadAbleToTick = false;
        }
        private void ThreadContinue(bool waitForEnd, int maximumStartupWait)
        {
            // Dispose nulls the fields, so work on local copies
            AutoResetEvent runFlag = threadRunFlag;
            ManualResetEvent stopFlag = threadStopFlag;
            if (runFlag == null || stopFlag == null)
                return;

            try
            {
                // The thread can still be on its way to the point where it waits for the next tick, for example while it
                // constructs a script. Telling it to continue already made it run on while the game does, too.
                // A constructor that never returns must not block the game forever.
                if (!stopFlag.WaitOne(Math.Min(maximumStartupWait, GetRemainingStartupTime())))
                    return;
                if (!IsInLoop) // It ended meanwhile
                    return;

                // Signal thread it can continue
                stopFlag.Reset();
                runFlag.Set();

                if (waitForEnd)
                    stopFlag.WaitOne();
            }
            catch (ObjectDisposedException)
            {
                // The flags were disposed because the thread ended meanwhile; there is nothing left to continue
            }
        }
        private int GetRemainingStartupTime()
        {
            return (int)Math.Max(0d, (constructionDeadline - DateTime.UtcNow).TotalMilliseconds);
        }
        private void ThreadWaitForContinue()
        {
            IsThreadAbleToTick = false;

            AutoResetEvent runFlag = threadRunFlag;
            ManualResetEvent stopFlag = threadStopFlag;

            // Signal thread to wait
            try
            {
                if (runFlag != null && stopFlag != null)
                {
                    stopFlag.Set();
                    runFlag.WaitOne();
                }
            }
            catch (ObjectDisposedException)
            {
                // The flags were disposed while this thread waited, which happens when the thread is shut down
            }

            IsThreadAbleToTick = true;
        }
        private void ThreadEnd()
        {
            Helper.WriteToDebugOutput(Priority.Default, "Thread {0} ({1}) ends.", ThreadId, ThreadName);
            IsThreadAbleToTick = false;
            IsInLoop = false;

            // Runs outside the entry point's try: an exception here would end the whole process.
            // Dispose may have run meanwhile (for example after a shutdown timed out).
            try
            {
                threadStopFlag?.Set();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        #endregion

        #region Functions
        // ThreadState is a flags enum: an unstarted background thread reports Unstarted | Background.
        private static bool IsUnstarted(ThreadState state)
        {
            return (state & ThreadState.Unstarted) != 0;
        }

        /// <summary>
        /// Gets the <see cref="Dispatcher"/> of this <see cref="NetThread"/>.
        /// </summary>
        /// <returns>The <see cref="Dispatcher"/> of this <see cref="NetThread"/>.</returns>
        public Dispatcher GetDispatcher()
        {
            return dispatcher;
        }
        #endregion

        #region Virtual
        public virtual void OnStartup() { }
        public virtual void OnTick() { }
        public virtual void OnEnd() { }
        #endregion

        /// <summary>
        /// Entry-point of the managed thread.
        /// </summary>
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
        private void ThreadEntryPoint()
        {
            try
            {
                ThreadBegin();
                OnStartup();

                ThreadWaitForContinue();
                while (IsRunning) // Checked first: a shut down can be requested before the first tick
                {
                    dispatcher?.ProcessQueue();

                    OnTick();
                    ThreadWaitForContinue();
                }

                OnEnd();
            }
            catch (ThreadAbortException)
            {
                // Do nothing...
            }
            catch (Exception ex)
            {
                Helper.WriteToDebugOutput(Priority.High, "Exception caught in NetThread entry point! Details: {0}", ex);
                Logger.LogErrorEx("Thread {0} ({1}) stopped because of an unhandled exception. Details: {2}", ThreadId, ThreadName, ex);
            }
            finally
            {
                // In a finally block, because an aborted thread does not run anything after the catch blocks
                ThreadEnd();
            }
        }

    }
}
