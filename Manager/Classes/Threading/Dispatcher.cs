using System;
using System.Collections.Concurrent;

using Manager.Extensions;

namespace Manager.Classes.Threading
{
    public class Dispatcher
    {

        #region Variables
        private NetThread theOwnerThread;
        private ConcurrentQueue<Action> queuedWork;
        #endregion

        #region Constructor
        public Dispatcher(NetThread ownerThread)
        {
            theOwnerThread = ownerThread;
            queuedWork = new ConcurrentQueue<Action>();
        }
        #endregion

        /// <summary>
        /// Runs the work queued before this call (work queued meanwhile runs on the next tick, so this always ends).
        /// An exception is logged and does not reach the thread loop, which would end the script's thread.
        /// </summary>
        public void ProcessQueue()
        {
            queuedWork.DrainPending(a => a?.Invoke(),
                ex => Logger.LogError(string.Format("[Dispatcher] Work queued for thread {0} threw an exception and was skipped. Details: {1}", theOwnerThread.ThreadName, ex)));
        }
        
        /// <summary>
        /// Dispatches a <see cref="Action"/> to this dispatcher without waiting for its results or anything.
        /// </summary>
        /// <param name="a">The action to dispatch.</param>
        /// <returns>False when the action was dropped because the thread is currently waiting.</returns>
        public bool DispatchAndForget(Action a)
        {
            // Don't allow anything to be added to the queue when the thread is currently waiting to
            // avoid multiple actions being queued up and invoked as soon as the thread no longer waits.
            if (theOwnerThread.IsCurrentlyWaiting)
                return false;

            queuedWork.Enqueue(a);
            return true;
        }

    }
}
