using System;
using System.IO;
using System.Reflection;

namespace Manager.Managers
{
    /// <summary>Finds the assemblies scripts and plugins need in the folders the <see cref="FileCacheManager"/> knows.</summary>
    internal static class DependencyResolver
    {
        /// <summary>Handler for <see cref="AppDomain.AssemblyResolve"/>.</summary>
        public static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            AssemblyName assemblyName = new AssemblyName(args.Name);

            if (assemblyName.Name.EndsWith(".resources", StringComparison.Ordinal))
                return null; // .NET asks for translations of messages, which nobody needs

            string assemblyFileName = string.Concat(assemblyName.Name, ".dll");

            Helper.WriteToDebugOutput(Priority.Default, "Trying to resolve dependency {0} ({1}) for assembly {2}", assemblyName.Name, assemblyFileName, args.RequestingAssembly == null ? "UNKNOWN" : args.RequestingAssembly.FullName);

            string assemblyFullPath = FileCacheManager.GetFullPathOfCachedFile(assemblyFileName);

            if (File.Exists(assemblyFullPath))
                return Assembly.UnsafeLoadFrom(assemblyFullPath);

            Logger.LogErrorEx("Could not find required dependency {0}! Game might crash!", assemblyFileName);
            return null;
        }
    }
}
