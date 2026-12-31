using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using IVSDKDotNet;

using Manager.Classes.Scripts;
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
        // Changed from script threads (StartScriptTask/StartScriptTimer), the render thread (the delayed disposer via
        // DelayedActionManager) and read by the UI: every access locks listLock. Callers iterate snapshots, so a task that
        // blocks (Wait) or ends meanwhile cannot break a loop or hold up other threads.
        private static readonly List<AdvancedTask> activeTasks = new List<AdvancedTask>();
        private static readonly object listLock = new object();
        #endregion

        #region Starting
        public static Guid StartManagerTimer(int interval, Action actionToExecute)
        {
            AdvancedTask task = new AdvancedTask(Guid.NewGuid(), Guid.Empty, TaskUseCase.Timer, interval);
            return StartTrackedTask(task, TaskCreationOptions.LongRunning, () => AdvancedTask.TimerStatic(task, actionToExecute), null, "Manager");
        }
        /// <summary>Starts a task for <paramref name="script"/>; a fault goes through the script error handling.</summary>
        public static Guid StartScriptTask(FoundScript script, Func<object> funcToExecute, Action<object> continueWithAction)
        {
            AdvancedTask task = new AdvancedTask(Guid.NewGuid(), script.ID, TaskUseCase.Custom, faultHandler: ex => ScriptManager.HandleScriptException(script, "Task", ex));
            return StartTrackedTask(task, TaskCreationOptions.None, funcToExecute, continueWithAction, "Script " + script.ID);
        }
        /// <summary>Starts a timer for <paramref name="script"/>; a fault goes through the script error handling.</summary>
        public static Guid StartScriptTimer(FoundScript script, int interval, Action actionToExecute)
        {
            AdvancedTask task = new AdvancedTask(Guid.NewGuid(), script.ID, TaskUseCase.Timer, interval, ex => ScriptManager.HandleScriptException(script, "Timer", ex));
            return StartTrackedTask(task, TaskCreationOptions.LongRunning, () => AdvancedTask.TimerStatic(task, actionToExecute), null, "Script " + script.ID);
        }

        /// <summary>
        /// Starts <paramref name="task"/>, registers it as active, and disposes and unregisters it 5 seconds after it ended.
        /// </summary>
        /// <returns>The ID of the task, or <see cref="Guid.Empty"/> if it could not be started.</returns>
        private static Guid StartTrackedTask(AdvancedTask task, TaskCreationOptions options, Func<object> work, Action<object> onCompleted, string owner)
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
                    args.Source.ID,
                    string.Format("Getting rid of task {0} from {1}.", args.Source.ID, owner),
                    DateTime.UtcNow.AddSeconds(5),
                    DisposeEndedTask,
                    args.Source);
            });

            if (!started)
                return Guid.Empty;

            lock (listLock)
                activeTasks.Add(task);

            return task.ID;
        }
        /// <summary>A <see cref="DelayedAction"/> callback: disposes the ended task and removes it from the active list.</summary>
        private static void DisposeEndedTask(DelayedAction a, object obj)
        {
            if (!(obj is AdvancedTask task))
            {
                Logger.LogWarningEx("The task disposer expected an AdvancedTask but got {0}.", obj == null ? "null" : obj.GetType().FullName);
                return;
            }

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
