using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Manager
{
    /// <summary>Debug output and small stream and resource helpers.</summary>
    internal static class Helper
    {
        public static void WriteToDebugOutput(Priority priority, string str, params object[] args)
        {
#if DEBUG
            if (!Configuration.Config.AllowWriteToDebugOutput)
                return;
            if (Debugger.IsAttached)
                Debugger.Log((int)priority, "IV-SDK .NET", string.Format(str + "\n", args));
#endif
        }
        public static void BreakInDebugger()
        {
#if DEBUG
            if (Debugger.IsAttached)
                Debugger.Break();
#endif
        }

        /// <summary>
        /// Frees what aborted scripts and plugins left behind. They are gone for good here, so their finalizers run now
        /// and not in the middle of a later frame.
        /// </summary>
        public static void CollectAbortedObjects()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        public static byte[] GetByteArray(Stream input)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                input.CopyTo(ms);
                return ms.ToArray();
            }
        }
        public static string GetContentOfEmbeddedResource(Assembly assembly, string resourceName)
        {
            string fullResourceName = assembly.GetManifestResourceNames().FirstOrDefault(str => str.EndsWith(resourceName, StringComparison.Ordinal));

            if (fullResourceName == null)
                return string.Empty;

            using (StreamReader reader = new StreamReader(assembly.GetManifestResourceStream(fullResourceName)))
                return reader.ReadToEnd();
        }
    }
}