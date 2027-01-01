using System;
using System.Collections.Concurrent;

using Manager.Extensions;

namespace Manager.Threading
{
    /// <summary>Work that other threads hand over to the main thread of the game.</summary>
    internal static class MainThreadQueues
    {
        private static readonly ConcurrentQueue<Action> actions = new ConcurrentQueue<Action>();
        private static readonly ConcurrentQueue<Action> scriptControl = new ConcurrentQueue<Action>();

        /// <summary>How many actions of <see cref="QueueAction"/> wait for the next frame.</summary>
        public static int PendingActionCount => actions.Count;

        /// <summary>Runs <paramref name="action"/> with the next Tick of the main thread.</summary>
        public static void QueueAction(Action action)
        {
            actions.Enqueue(action);
        }
        /// <summary>
        /// Queues loading, aborting or reloading of scripts and plugins. The console and the manager window run on the render
        /// thread: done right there, a script could be taken apart while the main thread is in the middle of its Tick.
        /// Runs with the pad event of the main thread, like the reload hotkey, so it also works in menus where scripts do not tick.
        /// </summary>
        public static void QueueScriptControl(Action action)
        {
            scriptControl.Enqueue(action);
        }

        // NEEDS TO BE CALLED FROM THE MAIN THREAD!
        public static void ProcessActions()
        {
            Process(actions, "main thread");
        }
        // NEEDS TO BE CALLED FROM THE MAIN THREAD!
        public static void ProcessScriptControl()
        {
            Process(scriptControl, "script control");
        }

        /// <summary>Forgets everything that did not run yet.</summary>
        public static void Clear()
        {
            while (actions.TryDequeue(out _)) { }
            while (scriptControl.TryDequeue(out _)) { }
        }

        /// <summary>
        /// Runs the actions that were queued before this call. Actions queued meanwhile (also by an action itself, for
        /// example to retry next frame) run on the next call, so the loop always ends. An action that throws is logged
        /// and does not stop the others or reach the game.
        /// </summary>
        private static void Process(ConcurrentQueue<Action> queue, string queueName)
        {
            queue.DrainPending(a => a?.Invoke(),
                ex => Logger.LogErrorEx("[MainThreadQueues] An action in the {0} queue threw an exception and was skipped: {1}", queueName, ex));
        }
    }
}
