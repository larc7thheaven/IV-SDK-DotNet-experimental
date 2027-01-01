using System.Collections.Generic;

using Manager.Classes.Threading;

namespace Manager.Managers
{
    // The real one needs the threads of the game. Records which script threads were told to end.
    internal static class ThreadManager
    {
        public static readonly List<int> ShutDown = new List<int>();

        public static bool TryShutdownThread(int threadId)
        {
            ShutDown.Add(threadId);
            return true;
        }
        public static bool TryGetThread(int threadId, out NetThread thread)
        {
            thread = null;
            return false;
        }
        public static bool WaitInThread(int threadId, int milliseconds) => false;
    }
}
