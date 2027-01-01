using System;
using System.Collections.Generic;

using IVSDKDotNet;

namespace TestScript
{
    /// <summary>
    /// Runs actions after a delay on the thread that calls <see cref="Process"/> (Main_Tick).
    /// <see cref="Add"/> may be called from any thread, e.g. from the ImGui render callback.
    /// </summary>
    public class DelayedCalling
    {
        private sealed class DelayedCall
        {
            public readonly DateTime CallAt;
            public readonly Action TheAction;
            public readonly string CallerName;

            public DelayedCall(DateTime callAt, Action action, string callerName)
            {
                CallAt = callAt;
                TheAction = action;
                CallerName = callerName;
            }
        }

        private readonly object syncRoot = new object();
        private readonly List<DelayedCall> delayedCalls = new List<DelayedCall>();

        public void Process()
        {
            List<DelayedCall> due = null;
            DateTime now = DateTime.UtcNow;

            lock (syncRoot)
            {
                for (int i = delayedCalls.Count - 1; i >= 0; i--)
                {
                    if (now <= delayedCalls[i].CallAt)
                        continue;

                    if (due == null)
                        due = new List<DelayedCall>();

                    due.Add(delayedCalls[i]);
                    delayedCalls.RemoveAt(i);
                }
            }

            if (due == null)
                return;

            // Run outside the lock so an action can queue further calls; oldest first.
            for (int i = due.Count - 1; i >= 0; i--)
            {
                DelayedCall delayedCall = due[i];
                try
                {
                    delayedCall.TheAction();
                }
                catch (Exception ex)
                {
                    IVGame.Console.PrintError(string.Format("An error occured while processing delayed calling queue for {0}! Details: {1}", delayedCall.CallerName, ex));
                }
            }
        }
        public void Add(TimeSpan executeIn, string className, Action actionToCall)
        {
            if (actionToCall == null)
                return;

            lock (syncRoot)
                delayedCalls.Add(new DelayedCall(DateTime.UtcNow.Add(executeIn), actionToCall, className));
        }
        public void ClearAll()
        {
            lock (syncRoot)
                delayedCalls.Clear();
        }
    }
}
