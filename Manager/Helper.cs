using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Numerics;
using System.Reflection;

using IVSDKDotNet;

namespace Manager
{
    /// <summary>Debug output and small stream, resource and file-listing helpers.</summary>
    internal static class Helper
    {

        #region Methods
        public static void WriteToDebugOutput(Priority priority, string str, params object[] args)
        {
#if DEBUG
            if (!Classes.Config.AllowWriteToDebugOutput)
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
        #endregion

        #region Functions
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
            string fullResourceName = assembly.GetManifestResourceNames().Where(str => str.EndsWith(resourceName, StringComparison.Ordinal)).FirstOrDefault();

            if (string.IsNullOrEmpty(fullResourceName))
                return string.Empty;

            // Get the target resource stream
            Stream stream = assembly.GetManifestResourceStream(fullResourceName);

            if (stream == null)
                return string.Empty;

            // Read the target resource
            using (StreamReader reader = new StreamReader(stream))
            {
                string result = reader.ReadToEnd();
                stream.Dispose();
                return result;
            }
        }

        // The Directory.GetFiles function does not normally support multiple wildcards, so here's a helper function whichs adds support for it
        public static string[] GetFilesInDirectoryNoThrow(string path, string searchPattern, SearchOption searchOption, bool retrieveFileNameOnly = false)
        {
            try
            {
                string[] files = null;

                // Check if searchPattern has multiple wildcasts
                if (!searchPattern.Contains("|"))
                {
                    files = Directory.GetFiles(path, searchPattern, searchOption);
                }
                else
                {
                    string[] wildcasts = searchPattern.Split('|');

                    for (int i = 0; i < wildcasts.Length; i++)
                    {
                        string wildcast = wildcasts[i];

                        if (i == 0)
                        {
                            // Initialize and populate the array
                            files = Directory.GetFiles(path, wildcast, searchOption);
                        }
                        else
                        {
                            // Append to the array
                            files = files.Concat(Directory.GetFiles(path, wildcast, searchOption)).ToArray();
                        }
                    }
                }

                if (retrieveFileNameOnly)
                {
                    // Only get the file name
                    for (int i = 0; i < files.Length; i++)
                    {
                        files[i] = Path.GetFileName(files[i]);
                    }
                }

                return files;
            }
            catch (Exception ex)
            {
                WriteToDebugOutput(Priority.Default, "Failed to get files in directory {0}! Details: {1}", path, ex);
            }

            return Array.Empty<string>();
        }
        #endregion

    }
}