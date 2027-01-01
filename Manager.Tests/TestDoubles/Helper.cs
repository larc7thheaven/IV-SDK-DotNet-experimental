namespace Manager
{
    // The real Helper reads Config (a wrapper SettingsFile); the tested code only needs the debug output hook.
    internal static class Helper
    {
        public static void WriteToDebugOutput(Priority priority, string str, params object[] args)
        {
        }
        public static void BreakInDebugger()
        {
        }
        public static void CollectAbortedObjects()
        {
        }
    }
}
