using System;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace Manager.Classes.Tasks
{

    public class TaskData
    {
        public AdvancedTask Source { get; }
        public object CustomData { get; }
        /// <summary>False when the task's function threw or the task was cancelled before it ran; CustomData is null then.</summary>
        public bool Succeeded { get; }

        public TaskData(AdvancedTask source, object customData, bool succeeded)
        {
            Source = source;
            CustomData = customData;
            Succeeded = succeeded;
        }
    }

    /// <summary>
    /// A cancellable task (or timer) started on behalf of a script or the manager itself, tracked by ID.
    /// </summary>
    public class AdvancedTask : IDisposable
    {
        #region Variables and Properties
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private Task task;

        public bool IsDisposed { get; private set; }

        public Guid ID { get; }
        public Guid OwnerID { get; }

        /// <summary>
        /// Receives exceptions thrown by the task's function, a timer tick or the continue-with action.
        /// Script tasks route them to the script error handling; null logs them.
        /// </summary>
        public Action<Exception> FaultHandler { get; }

        private int timerInterval;
        /// <summary>Milliseconds between two timer ticks, at least 1. Can be changed while the timer runs.</summary>
        public int TimerInterval
        {
            get => timerInterval;
            // The wait between two ticks needs a positive time
            set => timerInterval = Math.Max(1, value);
        }
        public bool PauseTimer { get; set; }

        /// <summary>The running task (including its continuation), or null when not started or disposed.</summary>
        public Task Task => IsDisposed ? null : task;
        #endregion

        #region Constructor
        public AdvancedTask(Guid id, Guid ownerId, int timerInterval = 100, Action<Exception> faultHandler = null)
        {
            ID = id;
            OwnerID = ownerId;
            TimerInterval = timerInterval;
            FaultHandler = faultHandler;
        }
        #endregion

        #region Methods
        public void Dispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;

            if (!cancellation.IsCancellationRequested)
                cancellation.Cancel();
            cancellation.Dispose();

            // Task.Dispose throws for a task that has not completed yet
            if (task != null && task.IsCompleted)
                task.Dispose();
            task = null;
        }
        #endregion

        #region Functions
        /// <summary>Hands <paramref name="ex"/> to <see cref="FaultHandler"/>, or logs it when there is none (or the handler throws).</summary>
        public void ReportFault(Exception ex)
        {
            if (FaultHandler != null)
            {
                try
                {
                    FaultHandler(ex);
                    return;
                }
                catch (Exception handlerEx)
                {
                    Logger.LogErrorEx("The fault handler of task {0} of {1} failed. Details: {2}", ID, OwnerID, handlerEx);
                }
            }

            Logger.LogErrorEx("Task {0} of {1} failed. Details: {2}", ID, OwnerID, ex);
        }

        /// <summary>Runs code of the script that owns this task. An exception goes to <see cref="ReportFault"/>.</summary>
        /// <returns>False if it threw.</returns>
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
        public bool TryRun(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                ReportFault(ex);
                return false;
            }
        }

        public bool RequestCancellation()
        {
            if (IsDisposed)
                return false;

            cancellation.Cancel();
            return true;
        }
        /// <returns>True also for a disposed task, because disposing it cancels it.</returns>
        public bool IsCancellationRequested()
        {
            return IsDisposed || cancellation.IsCancellationRequested;
        }

        /// <summary>
        /// Blocks for up to <paramref name="millisecondsTimeout"/>, returning early (with true) when cancellation is requested.
        /// </summary>
        public bool Wait(int millisecondsTimeout)
        {
            if (IsDisposed)
                return false;

            try
            {
                return cancellation.Token.WaitHandle.WaitOne(millisecondsTimeout);
            }
            catch (ObjectDisposedException)
            {
                // Disposed by another thread while waiting
                return false;
            }
        }

        /// <summary>
        /// Starts the <see cref="AdvancedTask"/>.
        /// </summary>
        /// <param name="options">The options of this task.</param>
        /// <param name="func">The function that should be executed by this task.</param>
        /// <param name="continueWithAction">Executed when <paramref name="func"/> has finished, also when it threw (see <see cref="TaskData.Succeeded"/>).</param>
        /// <returns>True if the task got started, otherwise false.</returns>
        public bool Start(TaskCreationOptions options, Func<object> func, Action<TaskData> continueWithAction)
        {
            if (IsDisposed || task != null)
                return false;

            object result = null;
            bool succeeded = false; // stays false when it is cancelled before it runs

            task = Task.Factory.StartNew(() => { succeeded = TryRun(() => result = func()); }, cancellation.Token, options, TaskScheduler.Default)
                .ContinueWith(_ => { TryRun(() => continueWithAction?.Invoke(new TaskData(this, result, succeeded))); }, TaskScheduler.Default);

            return true;
        }
        #endregion

        /// <summary>The function of a timer: runs <paramref name="action"/> every <see cref="TimerInterval"/> milliseconds until the task is cancelled.</summary>
        public void RunTimer(Action action)
        {
            while (!IsCancellationRequested())
            {
                if (!PauseTimer)
                    action?.Invoke();

                Wait(TimerInterval);
            }
        }

    }

}
