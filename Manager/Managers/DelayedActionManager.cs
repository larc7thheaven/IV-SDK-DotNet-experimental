using System;
using System.Collections.Generic;

using Manager.Classes;
using Manager.Classes.Tasks;

namespace Manager.Managers
{
    internal static class DelayedActionManager
    {

        #region Variables
        // Added from any thread (task/timer completion callbacks run on thread pool threads), processed on the render
        // thread: every access locks listLock. Due actions are taken out under the lock and invoked outside of it.
        private static List<DelayedAction> delayedActions;
        private static readonly object listLock = new object();
        private static readonly List<DelayedAction> dueActions = new List<DelayedAction>();
        #endregion

        #region Methods

        public static void Init()
        {
            lock (listLock)
                delayedActions = new List<DelayedAction>();
        }
        public static void Shutdown()
        {
            lock (listLock)
            {
                if (delayedActions != null)
                {
                    delayedActions.Clear();
                    delayedActions = null;
                }
            }
        }

        // Should normally be called from the main thread but we call it from the render thread for now
        public static void Process()
        {
            DateTime dtNow = DateTime.UtcNow;

            // Take the due actions out of the list
            dueActions.Clear();
            lock (listLock)
            {
                if (delayedActions == null || delayedActions.Count == 0)
                    return;

                for (int i = delayedActions.Count - 1; i >= 0; i--)
                {
                    DelayedAction dA = delayedActions[i];

                    if (dtNow >= dA.ExecuteIn)
                    {
                        delayedActions.RemoveAt(i);
                        dueActions.Add(dA);
                    }
                }
            }

            // Execute them in the order they were added, outside the lock (an action may start a new delayed action)
            for (int i = dueActions.Count - 1; i >= 0; i--)
            {
                DelayedAction dA = dueActions[i];
                try
                {
                    if (dA.ActionToExecute != null)
                    {
                        if (!string.IsNullOrEmpty(dA.Purpose))
                            Logger.LogDebugEx("Delayed Action triggered. Purpose: {0}", dA.Purpose);
                        dA.ActionToExecute.Invoke(dA, dA.Parameter);
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorEx("An error occured while executing delayed action. DA Purpose: {0}, Details: {1}", dA.Purpose, ex.ToString());
                }
            }
            dueActions.Clear();
        }

        public static void StartDelayedAction(Guid id, string purpose, DateTime executeIn, Action<DelayedAction, object> actionToExecute, object parameter)
        {
            lock (listLock)
            {
                if (delayedActions == null) // Shutdown ran meanwhile (for example a task that ended while the game closes)
                    return;

                delayedActions.Add(new DelayedAction(id, purpose, executeIn, actionToExecute, parameter));
            }
        }

        #endregion

        #region Functions
        public static int GetDelayedActionsCount()
        {
            lock (listLock)
                return delayedActions == null ? 0 : delayedActions.Count;
        }
        #endregion

    }
}
