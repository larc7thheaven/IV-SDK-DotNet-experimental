using System;
using System.Threading;
using System.Threading.Tasks;

namespace Manager.Classes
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
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private Task _task;

        public bool IsDisposed { get; private set; }

        public Guid ID { get; }
        public Guid OwnerID { get; }
        public TaskUseCase UseCase { get; }

        /// <summary>Milliseconds between two timer ticks. Can be changed while the timer runs.</summary>
        public int TimerInterval { get; set; }
        public bool PauseTimer { get; set; }

        /// <summary>The running task (including its continuation), or null when not started or disposed.</summary>
        public Task Task => IsDisposed ? null : _task;
        #endregion

        #region Constructor
        public AdvancedTask(Guid id, Guid ownerId, TaskUseCase useCase, int timerInterval = 100)
        {
            ID = id;
            OwnerID = ownerId;
            UseCase = useCase;
            TimerInterval = timerInterval;
        }
        #endregion

        #region Methods
        public void Dispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;

            if (!_cancellation.IsCancellationRequested)
                _cancellation.Cancel();
            _cancellation.Dispose();

            // Task.Dispose throws for a task that has not completed yet
            if (_task != null && _task.IsCompleted)
                _task.Dispose();
            _task = null;
        }
        #endregion

        #region Functions
        public bool RequestCancellation()
        {
            if (IsDisposed)
                return false;

            _cancellation.Cancel();
            return true;
        }
        public bool IsCancellationRequested()
        {
            return !IsDisposed && _cancellation.IsCancellationRequested;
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
                return _cancellation.Token.WaitHandle.WaitOne(millisecondsTimeout);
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
            if (IsDisposed || _task != null)
                return false;

            _task = Task.Factory.StartNew(func, _cancellation.Token, options, TaskScheduler.Default).ContinueWith(t =>
            {
                if (t.IsFaulted)
                    Logger.LogError(string.Format("Task {0} of {1} failed. Details: {2}", ID, OwnerID, t.Exception.InnerException));

                bool succeeded = t.Status == TaskStatus.RanToCompletion;
                continueWithAction?.Invoke(new TaskData(this, succeeded ? t.Result : null, succeeded));
            });

            return true;
        }
        #endregion

        // - - - STATIC STUFF - - -

        // Timer
        public static object TimerStatic(AdvancedTask advancedTask, Action actionToExecute)
        {
            try
            {
                while (!advancedTask.IsCancellationRequested())
                {
                    // Check if timer is paused
                    if (advancedTask.PauseTimer)
                    {
                        advancedTask.Wait(advancedTask.TimerInterval);
                        continue;
                    }

                    // Execute target action
                    actionToExecute?.Invoke();

                    // Sleep
                    advancedTask.Wait(advancedTask.TimerInterval);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("An error occured in Timer {0} for Script {1}. Details: {2}", advancedTask.ID, advancedTask.OwnerID, ex));
            }

            return null;
        }

        // Delayed Action things
        /// <summary>
        /// Automatically gets rid of the given task.
        /// <para>Should be used with the <see cref="DelayedAction(string, TimeSpan, Action{DelayedAction, object}, object)"/> constructor.</para>
        /// </summary>
        /// <param name="a">Reference to the <see cref="DelayedAction"/>.</param>
        /// <param name="obj">Extra parameters. In this case the <see cref="ServerTask"/> that should be disposed.</param>
        public static void TaskDisposer(DelayedAction a, object obj)
        {
            AdvancedTask st = (AdvancedTask)obj;
            if (st != null)
            {
                st.Dispose();
                Main.Instance.RemoveActiveTask(st);
            }
        }

    }

}
