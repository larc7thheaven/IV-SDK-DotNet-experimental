using System;
using System.Reflection;

namespace Manager.Classes
{
    /// <summary>Logs why a script or plugin file could not be loaded.</summary>
    internal static class AssemblyLoadErrors
    {
        private const string Separator = "=======================================================================================";

        /// <param name="kind">What was loaded, for example "script".</param>
        public static void Log(string kind, string fileName, Exception ex)
        {
            Logger.LogError(Separator);
            Logger.LogErrorEx("An exception occured while trying to load {0} '{1}'!", kind, fileName);
            Logger.LogErrorEx("Details: {0}", ex);

            // Names the missing dependency, which the exception itself does not
            if (ex is ReflectionTypeLoadException typeLoadException)
            {
                for (int i = 0; i < typeLoadException.LoaderExceptions.Length; i++)
                    Logger.LogErrorEx("- LoaderException #{0}: {1}", i + 1, typeLoadException.LoaderExceptions[i]);
            }

            Logger.LogError(Separator);
        }
    }
}
