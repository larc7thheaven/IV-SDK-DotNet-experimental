using System;

namespace Manager.Common
{
    internal static class GuardedSteps
    {
        /// <summary>Runs <paramref name="steps"/> in this order. One that throws is logged and must not skip the ones after it.</summary>
        /// <param name="what">What the steps do together, for the log.</param>
        public static void RunAll(string what, params Action[] steps)
        {
            foreach (Action step in steps)
            {
                try
                {
                    step();
                }
                catch (Exception ex)
                {
                    Logger.LogErrorEx("Error while {0}! Details: {1}", what, ex);
                }
            }
        }
    }
}