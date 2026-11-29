using System;
using System.Collections.Concurrent;

namespace Manager.Extensions
{
    public static class ConcurrentQueueExtensions
    {

        /// <summary>
        /// Runs <paramref name="run"/> for the items that were queued before this call. Items queued meanwhile (also by
        /// <paramref name="run"/> itself, for example to retry next frame) are left for the next call, so this always ends.
        /// An item that throws is passed to <paramref name="onError"/> and does not stop the others.
        /// </summary>
        /// <returns>How many items were taken out of the queue.</returns>
        public static int DrainPending<T>(this ConcurrentQueue<T> queue, Action<T> run, Action<Exception> onError)
        {
            if (queue == null) // Shutdown may have run meanwhile
                return 0;

            int pending = queue.Count;
            int taken = 0;
            for (; taken < pending; taken++)
            {
                if (!queue.TryDequeue(out T item))
                    break;

                try
                {
                    run(item);
                }
                catch (Exception ex)
                {
                    onError?.Invoke(ex);
                }
            }

            return taken;
        }

    }
}
