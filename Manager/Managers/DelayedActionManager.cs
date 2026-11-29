using System;
using System.Collections.Generic;

using Manager.Classes;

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

            // Take the due actions out of the list. (The NULL entries the original code had to skip came from
            // StartDelayedAction racing with this loop on another thread; with the lock there are none, the check stays.)
            dueActions.Clear();
            lock (listLock)
            {
                if (delayedActions == null || delayedActions.Count == 0)
                    return;

                for (int i = delayedActions.Count - 1; i >= 0; i--)
                {
                    DelayedAction dA = delayedActions[i];

                    if (dA == null || dtNow >= dA.ExecuteIn)
                    {
                        delayedActions.RemoveAt(i);
                        if (dA != null)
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
                            Logger.LogDebug(string.Format("Delayed Action triggered. Purpose: {0}", dA.Purpose));
                        dA.ActionToExecute.Invoke(dA, dA.Parameter);
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError(string.Format("An error occured while executing delayed action. DA Purpose: {0}, Details: {1}", dA.Purpose, ex.ToString()));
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
