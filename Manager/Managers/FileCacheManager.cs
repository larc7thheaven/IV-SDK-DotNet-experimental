using System;
using System.IO;
using System.Linq;

using Manager.Classes;

namespace Manager.Managers
{
    /// <summary>Knows the mod files in the game folders, so that looking one up does not read the disk.</summary>
    internal static class FileCacheManager
    {

        #region Consts
        // Several patterns are separated by '|'
        private const string DependencyFilter = "*.dll";
        private const string GeneralFilter = "*.asi|*.dll";
        private const string ScriptsFilter = "*.ivsdk.dll|*.net.dll";
        private const string AsiFilter = "*.asi";

        private const Folder WatchedFolders = Folder.Main | Folder.Scripts | Folder.IVSDKDotNet_Scripts;

        #endregion

        #region Variables
        private static bool wasInitialized;

        /// <summary>A cached folder. Only the ones whose files can change while the game runs have a watcher.</summary>
        private sealed class CachedFolder
        {
            public readonly Folder Id;
            public readonly string Path;
            public readonly string Filter;
            public volatile string[] Files = Array.Empty<string>();
            public FileSystemWatcher Watcher;

            public CachedFolder(Folder id, string path, string filter)
            {
                Id = id;
                Path = path;
                Filter = filter;
            }
        }

        // In the order they are searched. Empty before Init and after Shutdown, when lookups can still happen (AppDomain.AssemblyResolve).
        private static volatile CachedFolder[] folders = Array.Empty<CachedFolder>();
        #endregion

        #region Methods
        /// <summary>Uses the folder of the game.</summary>
        public static void Init()
        {
            string directory;
            try
            {
                directory = Path.GetDirectoryName(Environment.GetCommandLineArgs()[0]);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Failed to get current directory from command line for the FileCacheManager! Trying to use fallback path. Details: {0}", ex);
                directory = Environment.CurrentDirectory;
            }

            Init(directory);
        }
        public static void Init(string directory)
        {
            if (wasInitialized)
                return;

            Logger.LogEx("The FileCacheManager was initialized for this directory: {0}", directory);

            CachedFolder[] newFolders =
            {
                new CachedFolder(Folder.Main,                   directory,                                              GeneralFilter),
                new CachedFolder(Folder.Scripts,                Path.Combine(directory, "scripts"),                     ScriptsFilter),
                new CachedFolder(Folder.Plugins,                Path.Combine(directory, "plugins"),                     AsiFilter),
                new CachedFolder(Folder.Update,                 Path.Combine(directory, "update"),                      AsiFilter),
                new CachedFolder(Folder.IVSDKDotNet_Bin,        Path.Combine(directory, "IVSDKDotNet", "bin"),          DependencyFilter),
                new CachedFolder(Folder.IVSDKDotNet_Scripts,    Path.Combine(directory, "IVSDKDotNet", "scripts"),      ScriptsFilter),
            };

            foreach (CachedFolder folder in newFolders)
            {
                Refresh(folder);

                if (WatchedFolders.HasFlag(folder.Id))
                    StartWatching(folder);
            }

            folders = newFolders;
            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;

            foreach (CachedFolder folder in folders)
                folder.Watcher?.Dispose();

            folders = Array.Empty<CachedFolder>();
        }

        /// <summary>Loading scripts calls this: without it a wrong boot order in Main would only show as no scripts being found.</summary>
        public static void ThrowIfNotInitialized(string caller)
        {
            if (!wasInitialized)
                throw new InvalidOperationException(caller + " needs the FileCacheManager, which was not initialized yet or already shut down.");
        }

        private static void StartWatching(CachedFolder folder)
        {
            try
            {
                Directory.CreateDirectory(folder.Path); // a watcher needs an existing folder

                FileSystemWatcher watcher = new FileSystemWatcher(folder.Path);
                watcher.Created += (sender, e) => OnFolderChanged(folder, e);
                watcher.Deleted += (sender, e) => OnFolderChanged(folder, e);
                watcher.Renamed += (sender, e) => OnFolderChanged(folder, e);
                watcher.EnableRaisingEvents = true;

                folder.Watcher = watcher;
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Could not watch the folder {0}. Files added to it are not found until the game is restarted. Details: {1}", folder.Path, ex);
            }
        }

        // Runs on a thread pool thread. An exception escaping from here ends the whole game process, so everything is caught and logged.
        private static void OnFolderChanged(CachedFolder folder, FileSystemEventArgs e)
        {
            try
            {
                Helper.WriteToDebugOutput(Priority.Default, "[FileSystemWatcher] Element '{0}' was '{1}' in path '{2}'.", e.Name, e.ChangeType, folder.Path);
                Refresh(folder);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[FileCacheManager] Could not update the file cache after a '{0}' change. Details: {1}", e.ChangeType, ex);
            }
        }
        /// <summary>Reads the files of the folder again. When that fails, the files known so far stay.</summary>
        private static void Refresh(CachedFolder folder)
        {
            try
            {
                folder.Files = folder.Filter.Split('|')
                    .SelectMany(pattern => Directory.GetFiles(folder.Path, pattern, SearchOption.TopDirectoryOnly))
                    .Distinct()
                    .ToArray();
            }
            catch (DirectoryNotFoundException)
            {
                folder.Files = Array.Empty<string>(); // most games have no plugins or update folder
            }
            catch (Exception ex)
            {
                Logger.LogWarningEx("[FileCacheManager] Could not read the files of {0}; still using the {1} found earlier. Details: {2}", folder.Path, folder.Files.Length, ex.Message);
            }
        }
        #endregion

        #region Functions

        public static string[] GetCachedFiles(Folder inFolder)
        {
            return folders.Where(x => inFolder.HasFlag(x.Id)).SelectMany(x => x.Files).ToArray();
        }
        /// <summary>
        /// True when <paramref name="path"/> is the file <paramref name="fileName"/> (a file name, or a relative path ending in one).
        /// Case-insensitive like the Windows file system; "Lib.dll" does not match "MyLib.dll".
        /// </summary>
        private static bool IsCachedFile(string path, string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || !path.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
                return false;

            int boundary = path.Length - fileName.Length - 1;
            return boundary < 0 || path[boundary] == '\\' || path[boundary] == '/';
        }

        /// <returns>The full path, or null when none of the files in <paramref name="inFolder"/> has this name.</returns>
        public static string GetFullPathOfCachedFile(string fileName, Folder inFolder = Folder.Any)
        {
            return GetCachedFiles(inFolder).FirstOrDefault(x => IsCachedFile(x, fileName));
        }
        /// <param name="versionRequirement">See <see cref="VersionHelper.DoesFileMeetRequirement"/>. Null or empty: any version.</param>
        public static bool IsFilePresent(string fileName, string versionRequirement = null, Folder inFolder = Folder.Any)
        {
            return GetCachedFiles(inFolder).Any(x => IsCachedFile(x, fileName) && VersionHelper.DoesFileMeetRequirement(x, versionRequirement));
        }
        #endregion

    }
}
