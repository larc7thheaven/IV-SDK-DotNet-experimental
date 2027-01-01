using Manager.Scripts;
namespace Manager
{
    // The real Helper reads Config (a wrapper SettingsFile); the tested code only needs the debug output hook.
    internal static class Helper
    {
        public static void WriteToDebugOutput(Priority priority, string str, params object[] args)
        {
        }
        /// <summary>What a script has embedded as its scriptConfig.json.</summary>
        public static string ScriptConfig;

        public static string GetContentOfEmbeddedResource(System.Reflection.Assembly assembly, string name) => ScriptConfig;
        public static byte[] GetByteArray(System.IO.Stream stream)
        {
            System.IO.MemoryStream copy = new System.IO.MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
        public static void BreakInDebugger()
        {
        }
        public static void CollectAbortedObjects()
        {
        }
    }
}
