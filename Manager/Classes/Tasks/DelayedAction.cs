using System;

namespace Manager.Classes.Tasks
{
    internal sealed class DelayedAction
    {
        /// <summary>Only used for logging.</summary>
        public string Purpose { get; }
        public DateTime ExecuteAtUtc { get; }
        public Action ActionToExecute { get; }

        public DelayedAction(string purpose, DateTime executeAtUtc, Action actionToExecute)
        {
            Purpose = purpose;
            ExecuteAtUtc = executeAtUtc;
            ActionToExecute = actionToExecute;
        }
    }
}
