using System;
#if DEBUG
using System.Diagnostics;
#endif
using System.Reflection;

namespace Manager.Classes
{
    /// <summary>Logs why a script or plugin file could not be loaded.</summary>
    internal static class AssemblyLoadErrors
    {
        private const string Separator = "=======================================================================================";

        /// <summary>Exception filter that logs the error.</summary>
        /// <returns>False in a debug build with a debugger, which then stops where the exception was thrown.</returns>
        /// <inheritdoc cref="Log"/>
        public static bool Handle(string kind, string fileName, Exception ex)
        {
            Log(kind, fileName, ex);

#if DEBUG
            return !Debugger.IsAttached;
#else
            return true;
#endif
        }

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
