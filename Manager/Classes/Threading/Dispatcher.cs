using System;
using System.Collections.Concurrent;

using Manager.Extensions;

namespace Manager.Classes.Threading
{
    public struct DispatchResult
    {
        #region Variables
        public object Result;
        public Exception Error;
        #endregion

        #region Constructor
        public DispatchResult(Exception error, object result)
        {
            Result = result;
            Error = error;
        }
        public DispatchResult(Exception error)
        {
            Result = null;
            Error = error;
        }
        #endregion

        public static DispatchResult Empty()
        {
            return new DispatchResult(null, null);
        }
    }

    public class Dispatcher
    {

        #region Variables
        private NetThread theOwnerThread;
        private ConcurrentQueue<Action> queuedWork;
        // Written by the owner thread, read by the dispatching thread: must be concurrent
        private ConcurrentDictionary<Guid, DispatchResult> dispatchedEventResults;
        #endregion

        #region Constructor
        public Dispatcher(NetThread ownerThread)
        {
            theOwnerThread = ownerThread;
            queuedWork = new ConcurrentQueue<Action>();
            dispatchedEventResults = new ConcurrentDictionary<Guid, DispatchResult>(2, 32);
        }
        #endregion

        /// <summary>
        /// Runs the work queued before this call (work queued meanwhile runs on the next tick, so this always ends).
        /// An exception is logged and does not reach the thread loop: it used to end the script's thread for good.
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

        /// <summary>
        /// Dispatches a <see cref="Action"/> to this dispatcher, waits for the dispatched <see cref="Action"/> to finish and then returns the result.
        /// </summary>
        /// <param name="a">The action to dispatch and wait for.</param>
        /// <returns>The dispatch result containing the exception that might occured while trying to execute the given action.</returns>
        public DispatchResult DispatchWithReturn(Action a)
        {
            // Don't allow anything to be added to the queue when the thread is currently waiting to
            // avoid multiple actions being queued up and invoked as soon as the thread no longer waits.
            if (theOwnerThread.IsCurrentlyWaiting)
                return DispatchResult.Empty();

            Guid eventId = Guid.NewGuid();

            // Add event to queue
            queuedWork.Enqueue(() =>
            {
                try
                {
                    a();
                    dispatchedEventResults[eventId] = new DispatchResult(null, null);
                }
                catch (Exception ex)
                {
                    dispatchedEventResults[eventId] = new DispatchResult(ex);
                }
            });

            // Wait for result. Stop waiting if the owner thread died: it will never run the work (the old loop spun forever).
            DispatchResult result;
            while (!dispatchedEventResults.TryRemove(eventId, out result))
            {
                if (!theOwnerThread.IsThreadAlive)
                    return new DispatchResult(new InvalidOperationException(string.Format("Thread {0} ended before it ran the dispatched work.", theOwnerThread.ThreadName)));

                theOwnerThread.Wait(0);
            }

            // Return the result
            return result;
        }
        /// <summary>
        /// Dispatches a <see cref="Func{TResult}"/> to this dispatcher, waits for the dispatched <see cref="Func{TResult}"/> to finish and then returns the result.
        /// </summary>
        /// <param name="func">The function to dispatch and wait for.</param>
        /// <returns>The dispatch result containing the exception that might occured while trying to execute the given function, and the return value of the function.</returns>
        public DispatchResult DispatchWithReturn<T>(Func<T> func)
        {
            // Don't allow anything to be added to the queue when the thread is currently waiting to
            // avoid multiple actions being queued up and invoked as soon as the thread no longer waits.
            if (theOwnerThread.IsCurrentlyWaiting)
                return DispatchResult.Empty();

            Guid eventId = Guid.NewGuid();

            // Add event to queue
            queuedWork.Enqueue(() =>
            {
                try
                {
                    T funcResult = func();
                    dispatchedEventResults[eventId] = new DispatchResult(null, funcResult);
                }
                catch (Exception ex)
                {
                    dispatchedEventResults[eventId] = new DispatchResult(ex);
                }
            });

            // Wait for result. Stop waiting if the owner thread died: it will never run the work (the old loop spun forever).
            DispatchResult result;
            while (!dispatchedEventResults.TryRemove(eventId, out result))
            {
                if (!theOwnerThread.IsThreadAlive)
                    return new DispatchResult(new InvalidOperationException(string.Format("Thread {0} ended before it ran the dispatched work.", theOwnerThread.ThreadName)));

                theOwnerThread.Wait(0);
            }

            // Return the result
            return result;
        }

    }
}
