using System;
using System.Collections.Generic;
using System.Linq;

namespace Manager.Classes
{
    /// <summary>
    /// A list that is changed rarely but read all the time, from any thread. Readers iterate <see cref="Snapshot"/>, an array that
    /// never changes, so an item can be added or removed in the middle of a loop (for example a script that throws in an event
    /// and gets aborted). Only the list operation itself is locked, never a call to other code.
    /// </summary>
    internal sealed class SnapshotList<T> where T : class
    {
        private readonly object listLock = new object();
        private readonly List<T> items = new List<T>();
        private readonly Action<T> onRemoved;
        private bool isOpen;
        private volatile T[] snapshot = Array.Empty<T>();

        /// <param name="onRemoved">Runs for every removed item before the snapshot without it is published. Must not call back into the list.</param>
        public SnapshotList(Action<T> onRemoved = null)
        {
            this.onRemoved = onRemoved;
        }

        /// <summary>The current items. Do not modify the array.</summary>
        public T[] Snapshot => snapshot;

        public void Open()
        {
            lock (listLock)
                isOpen = true;
        }
        /// <summary>Removes everything and refuses new items until <see cref="Open"/> is called again.</summary>
        public void Close()
        {
            RemoveWhere(x => true, close: true);
        }

        /// <returns>False when the list is closed or already contains <paramref name="item"/>.</returns>
        public bool Add(T item)
        {
            lock (listLock)
            {
                if (!isOpen || items.Contains(item))
                    return false;

                items.Add(item);
                snapshot = items.ToArray();
                return true;
            }
        }
        /// <returns>False when the list does not contain <paramref name="item"/>.</returns>
        public bool Remove(T item)
        {
            return RemoveWhere(x => x == item) != 0;
        }
        /// <summary>Calls <paramref name="tryEnd"/> for each of <paramref name="candidates"/>, outside the lock, and then removes those it returned true for.</summary>
        /// <returns>The items that ended, also ones that were removed from the list meanwhile.</returns>
        public IReadOnlyCollection<T> EndAndRemove(IEnumerable<T> candidates, Predicate<T> tryEnd)
        {
            HashSet<T> ended = new HashSet<T>(candidates.Where(x => tryEnd(x)));
            RemoveWhere(ended.Contains);
            return ended;
        }
        /// <returns>How many items were removed.</returns>
        public int RemoveWhere(Predicate<T> match)
        {
            return RemoveWhere(match, close: false);
        }
        private int RemoveWhere(Predicate<T> match, bool close)
        {
            lock (listLock)
            {
                if (close)
                    isOpen = false;

                int removed = items.RemoveAll(x =>
                {
                    if (!match(x))
                        return false;

                    onRemoved?.Invoke(x);
                    return true;
                });

                if (removed != 0)
                    snapshot = items.ToArray();

                return removed;
            }
        }
    }
}
