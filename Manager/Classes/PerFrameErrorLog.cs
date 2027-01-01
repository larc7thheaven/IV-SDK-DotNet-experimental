using System;

namespace Manager.Classes
{
    /// <summary>Logs the errors of code that runs every frame: the first five, and then only every 600th (about every ten seconds).</summary>
    internal sealed class PerFrameErrorLog
    {
        private int count;

        public void Log(string message, Exception ex)
        {
            count++;

            if (count <= 5 || count % 600 == 0)
                Logger.LogErrorEx("{0} (occurrence {1}). Details: {2}", message, count, ex);
        }
    }
}
