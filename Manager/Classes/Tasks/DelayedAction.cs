using System;

namespace Manager.Classes.Tasks
{
    internal sealed class DelayedAction
    {
        #region Properties
        /// <summary>Only used for logging.</summary>
        public string Purpose { get; }
        public DateTime ExecuteAtUtc { get; }
        public Action ActionToExecute { get; }
        #endregion

        #region Constructor
        public DelayedAction(string purpose, DateTime executeAtUtc, Action actionToExecute)
        {
            Purpose = purpose;
            ExecuteAtUtc = executeAtUtc;
            ActionToExecute = actionToExecute;
        }
        #endregion
    }
}
