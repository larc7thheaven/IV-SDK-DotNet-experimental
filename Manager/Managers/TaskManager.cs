using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Manager.Classes.Tasks;

namespace Manager.Managers
{
    /// <summary>
    /// Owns the tasks and timers started by scripts and by the Manager itself: starts them, keeps the active list,
    /// and disposes each one 5 seconds after it ended.
    /// </summary>
    internal static class TaskManager
    {

        #region Variables
        // Changed from script threads, the render thread (the delayed disposer via
        // DelayedActionManager) and read by the UI: every access locks listLock. Callers iterate snapshots, so a task that
        // blocks (Wait) or ends meanwhile cannot break a loop or hold up other threads.
        private static readonly List<AdvancedTask> activeTasks = new List<AdvancedTask>();
        private static readonly object listLock = new object();
        #endregion

        #region Starting
        /// <param name="ownerId">The script that owns the task (see <see cref="CancelTasksOf"/>), or <see cref="Guid.Empty"/> for the Manager itself.</param>
        /// <param name="continueWithAction">Gets the result of the task after it succeeded. Can be null.</param>
        /// <param name="faultHandler">Gets the exception of a task that failed. Without one it is logged.</param>
        /// <returns>The ID of the task, or <see cref="Guid.Empty"/> if it could not be started.</returns>
        public static Guid StartTask(Guid ownerId, Func<object> funcToExecute, Action<object> continueWithAction, Action<Exception> faultHandler = null)
        {
            AdvancedTask task = new AdvancedTask(Guid.NewGuid(), ownerId, TaskUseCase.Custom, faultHandler: faultHandler);
            return StartTrackedTask(task, TaskCreationOptions.None, funcToExecute, continueWithAction);
        }
        /// <summary>Starts a timer that runs <paramref name="actionToExecute"/> every <paramref name="interval"/> milliseconds until it is cancelled.</summary>
        /// <inheritdoc cref="StartTask"/>
        public static Guid StartTimer(Guid ownerId, int interval, Action actionToExecute, Action<Exception> faultHandler = null)
        {
            AdvancedTask task = new AdvancedTask(Guid.NewGuid(), ownerId, TaskUseCase.Timer, interval, faultHandler);
            return StartTrackedTask(task, TaskCreationOptions.LongRunning, () =>
            {
                task.RunTimer(actionToExecute);
                return null;
            }, null);
        }

        /// <summary>
        /// Starts <paramref name="task"/>, registers it as active, and disposes and unregisters it 5 seconds after it ended.
        /// </summary>
        /// <returns>The ID of the task, or <see cref="Guid.Empty"/> if it could not be started.</returns>
        private static Guid StartTrackedTask(AdvancedTask task, TaskCreationOptions options, Func<object> work, Action<object> onCompleted)
        {
            bool started = task.Start(options, work, (TaskData args) =>
            {
                if (args.Succeeded && onCompleted != null)
                {
                    try
                    {
                        onCompleted(args.CustomData);
                    }
                    catch (Exception ex)
                    {
                        args.Source.ReportFault(ex);
                    }
                }

                DelayedActionManager.StartDelayedAction(
                    string.Format("Getting rid of task {0} from {1}.", task.ID, task.OwnerID == Guid.Empty ? "the Manager" : "script " + task.OwnerID),
                    DateTime.UtcNow.AddSeconds(5),
                    () => DisposeEndedTask(task));
            });

            if (!started)
                return Guid.Empty;

            lock (listLock)
                activeTasks.Add(task);

            return task.ID;
        }
        private static void DisposeEndedTask(AdvancedTask task)
        {
            task.Dispose();

            lock (listLock)
                activeTasks.Remove(task);
        }
        #endregion

        #region Control
        private static AdvancedTask Find(Guid id)
        {
            lock (listLock)
                return activeTasks.Find(x => x.ID == id);
        }

        public static void Wait(Guid id, int milliseconds)
        {
            Find(id)?.Wait(milliseconds);
        }
        public static void RequestCancellation(Guid id)
        {
            Find(id)?.RequestCancellation();
        }
        public static void SetTimerPaused(Guid id, bool pause)
        {
            AdvancedTask t = Find(id);
            if (t != null)
                t.PauseTimer = pause;
        }
        public static void SetTimerInterval(Guid id, int interval)
        {
            AdvancedTask t = Find(id);
            if (t != null)
                t.TimerInterval = interval;
        }

        /// <summary>Pauses and cancels every task and timer owned by the script <paramref name="ownerId"/>.</summary>
        public static void CancelTasksOf(Guid ownerId)
        {
            // Guid.Empty owns the Manager's own timers (and is the ID of a script that never got its instance)
            if (ownerId == Guid.Empty)
                return;

            AdvancedTask[] tasks = GetActiveTasksSnapshot().Where(x => x.OwnerID == ownerId).ToArray();

            for (int i = 0; i < tasks.Length; i++)
            {
                tasks[i].PauseTimer = true;
                tasks[i].RequestCancellation();
            }
        }

        /// <summary>
        /// Cancels every active task, waits up to <paramref name="timeout"/> for them to end, disposes them and clears the list.
        /// </summary>
        public static void StopAll(TimeSpan timeout)
        {
            AdvancedTask[] tasks = GetActiveTasksSnapshot();
            if (tasks.Length == 0)
                return;

            DateTime startTime = DateTime.UtcNow;

            try
            {
                // A task can already be disposed (its delayed disposer ran), and Task.WaitAll throws for null entries, so skip those.
                List<Task> tasksToCancel = new List<Task>(tasks.Length);
                for (int i = 0; i < tasks.Length; i++)
                {
                    Task runningTask = tasks[i].Task;
                    if (runningTask != null)
                        tasksToCancel.Add(runningTask);

                    tasks[i].RequestCancellation();
                }

                if (Task.WaitAll(tasksToCancel.ToArray(), timeout))
                {
                    for (int i = 0; i < tasks.Length; i++)
                        tasks[i].Dispose();

                    TimeSpan took = DateTime.UtcNow - startTime;
                    Logger.LogDebugEx("{0} active tasks stopped. This process took {1}.{2} seconds.", tasks.Length, took.Seconds, took.Milliseconds);
                }
                else
                {
                    Logger.LogWarningEx("Could not get rid of {0} active tasks after waiting for {1} seconds.", tasks.Length, timeout.TotalSeconds);
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Stopping {0} active tasks failed. Details: {1}", tasks.Length, ex);
            }

            lock (listLock)
                activeTasks.Clear();
        }
        #endregion

        #region Queries
        public static AdvancedTask[] GetActiveTasksSnapshot()
        {
            lock (listLock)
                return activeTasks.ToArray();
        }
        public static int GetActiveTasksCount()
        {
            lock (listLock)
                return activeTasks.Count;
        }
        public static int GetActiveTasksCountOf(Guid ownerId)
        {
            lock (listLock)
                return activeTasks.Count(x => x.OwnerID == ownerId);
        }
        #endregion

    }
}
