using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Manager.Managers
{
    internal static class FileCacheManager
    {

        #region Consts
        private const string DEPENDENCY_FILTER = "*.dll";
        private const string GENERAL_FILTER = "*.asi|*.dll";
        private const string SCRIPTS_FILTER = "*.ivsdk.dll|*.net.dll|*.cs|*.vb";
        // Directory.GetFiles patterns: without the '*' this only matched a file literally named ".asi", so the plugins and
        // update folders were always cached empty and script dependency / incompatible mod checks never saw ASI mods there
        private const string ASI_FILTER = "*.asi";
        #endregion

        #region Variables
        private static bool wasInitialized;

        private static string currDir;
        private static string scriptsFolder;
        private static string pluginsFolder;
        private static string updateFolder;
        private static string ivsdkdotnetBinFolder;
        private static string ivsdkdotnetScriptsFolder;

        private static ConcurrentDictionary<Folder, string[]> cachedFiles;
        private static readonly ConcurrentDictionary<Folder, string[]> emptyCache = new ConcurrentDictionary<Folder, string[]>();

        // Lookups can run before Init or after Shutdown (e.g. from AppDomain.AssemblyResolve); they then see an empty cache
        private static ConcurrentDictionary<Folder, string[]> CurrentCache => cachedFiles ?? emptyCache;
        private static FileSystemWatcher[] watchers;
        #endregion

        #region Events

        // Public
        public delegate void OnDirectoryChangedDelegate(WatcherChangeTypes eventType, EventArgs e);
        public static event OnDirectoryChangedDelegate OnDirectoryChanged;

        // Local
        private static void FileManager_Created(object sender, FileSystemEventArgs e)
        {
            RaiseChangedEvent(sender, WatcherChangeTypes.Created, e);
        }
        private static void FileManager_Deleted(object sender, FileSystemEventArgs e)
        {
            RaiseChangedEvent(sender, WatcherChangeTypes.Deleted, e);
        }
        private static void FileManager_Renamed(object sender, RenamedEventArgs e)
        {
            RaiseChangedEvent(sender, WatcherChangeTypes.Renamed, e);
        }

        #endregion

        #region Methods
        public static void Init()
        {
            if (wasInitialized)
                return;

            // Get current directory
            try
            {
                currDir = Path.GetDirectoryName(Environment.GetCommandLineArgs()[0]);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Failed to get current directory from command line for the FileCacheManager! Trying to use fallback path. Details: {0}", ex);
                currDir = Environment.CurrentDirectory;
            }

            Logger.LogEx("The FileCacheManager was initialized for this directory: {0}", currDir);
            Helper.WriteToDebugOutput(Priority.Default, "The FileCacheManager was initialized for this directory: {0}", currDir);

            // Construct paths
            scriptsFolder =             Path.Combine(currDir, "scripts");
            pluginsFolder =             Path.Combine(currDir, "plugins");
            updateFolder =              Path.Combine(currDir, "update");
            ivsdkdotnetBinFolder =      Path.Combine(currDir, "IVSDKDotNet", "bin");
            ivsdkdotnetScriptsFolder =  Path.Combine(currDir, "IVSDKDotNet", "scripts");

            // Store files from certain folders for later lookup
            cachedFiles = new ConcurrentDictionary<Folder, string[]>();
            cachedFiles.TryAdd(Folder.Main,                     Helper.GetFilesInDirectoryNoThrow(currDir,                  GENERAL_FILTER,     SearchOption.TopDirectoryOnly));
            cachedFiles.TryAdd(Folder.Scripts,                  Helper.GetFilesInDirectoryNoThrow(scriptsFolder,            SCRIPTS_FILTER,     SearchOption.TopDirectoryOnly));
            cachedFiles.TryAdd(Folder.Plugins,                  Helper.GetFilesInDirectoryNoThrow(pluginsFolder,            ASI_FILTER,         SearchOption.TopDirectoryOnly));
            cachedFiles.TryAdd(Folder.Update,                   Helper.GetFilesInDirectoryNoThrow(updateFolder,             ASI_FILTER,         SearchOption.TopDirectoryOnly));
            cachedFiles.TryAdd(Folder.IVSDKDotNet_bin,          Helper.GetFilesInDirectoryNoThrow(ivsdkdotnetBinFolder,     DEPENDENCY_FILTER,  SearchOption.TopDirectoryOnly));
            cachedFiles.TryAdd(Folder.IVSDKDotNet_Scripts,      Helper.GetFilesInDirectoryNoThrow(ivsdkdotnetScriptsFolder, SCRIPTS_FILTER,     SearchOption.TopDirectoryOnly));

            // Install file system watchers for directories whos files might change
            watchers = new FileSystemWatcher[3]
            {
                CreateWatcher(currDir),
                CreateWatcher(scriptsFolder),
                CreateWatcher(ivsdkdotnetScriptsFolder),
            };

            for (int i = 0; i < watchers.Length; i++)
            {
                FileSystemWatcher watcher = watchers[i];

                if (watcher == null)
                    continue;

                watcher.Created += FileManager_Created;
                watcher.Deleted += FileManager_Deleted;
                watcher.Renamed += FileManager_Renamed;
                watcher.EnableRaisingEvents = true;
            }

            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;

            if (watchers != null)
            {
                for (int i = 0; i < watchers.Length; i++)
                {
                    FileSystemWatcher watcher = watchers[i];

                    if (watcher == null)
                        continue;

                    watcher.EnableRaisingEvents = false;
                    watcher.Created -= FileManager_Created;
                    watcher.Deleted -= FileManager_Deleted;
                    watcher.Renamed -= FileManager_Renamed;
                    watcher.Dispose();
                }
                watchers = null;
            }
            if (cachedFiles != null)
            {
                cachedFiles.Clear();
                cachedFiles = null;
            }
        }

        // Runs on a thread pool thread (FileSystemWatcher). An exception escaping from here ends the whole game process,
        // so everything is caught and logged. Possible before: cachedFiles null (file event during Shutdown), a folder
        // without a cached entry (SequenceEqual(null) threw), or an OnDirectoryChanged handler that throws.
        private static void RaiseChangedEvent(object sender, WatcherChangeTypes eventType, EventArgs e)
        {
            try
            {
                FileSystemWatcher theWatcher = sender as FileSystemWatcher;
                FileSystemEventArgs eventArgs = e as FileSystemEventArgs;
                ConcurrentDictionary<Folder, string[]> cache = cachedFiles;

                if (theWatcher == null || cache == null)
                    return;

                Helper.WriteToDebugOutput(Priority.Default, "[FileSystemWatcher] Element '{0}' was '{1}' in path '{2}'.", eventArgs?.Name, eventType, theWatcher.Path);

                // Update cached files
                if (theWatcher.Path == currDir)
                    RefreshCachedFolder(cache, Folder.Main, currDir, GENERAL_FILTER);
                else if (theWatcher.Path == scriptsFolder)
                    RefreshCachedFolder(cache, Folder.Scripts, scriptsFolder, SCRIPTS_FILTER);
                else if (theWatcher.Path == ivsdkdotnetScriptsFolder)
                    RefreshCachedFolder(cache, Folder.IVSDKDotNet_Scripts, ivsdkdotnetScriptsFolder, SCRIPTS_FILTER);

                // Invoke event
                OnDirectoryChanged?.Invoke(eventType, e);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[FileCacheManager] Could not update the file cache after a '{0}' change. Details: {1}", eventType, ex);
            }
        }
        private static void RefreshCachedFolder(ConcurrentDictionary<Folder, string[]> cache, Folder folder, string path, string filter)
        {
            // Get the new files in dir
            string[] newFiles = Helper.GetFilesInDirectoryNoThrow(path, filter, SearchOption.TopDirectoryOnly) ?? Array.Empty<string>();

            // Only update if the sequences are different (the latest scan always wins)
            if (!cache.TryGetValue(folder, out string[] oldFiles) || oldFiles == null || !newFiles.SequenceEqual(oldFiles))
                cache[folder] = newFiles;
        }
        #endregion

        #region Functions
        public static int GetCachedFilesCount()
        {
            if (!wasInitialized)
                return 0;

            return CurrentCache.Count;
        }

        private static FileSystemWatcher CreateWatcher(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    Helper.WriteToDebugOutput(Priority.Default, "Creating directory '{0}' for FileSystemWatcher because it did not exist yet.", path);
                    Directory.CreateDirectory(path);
                }

                return new FileSystemWatcher(path);
            }
            catch (Exception ex)
            {
                Logger.LogError("An error occured while creating a new FileSystemWatcher for the FileCacheManager!");
                Logger.LogError("IV-SDK .NET might not be able to find script files or dependencies!");
                Logger.LogErrorEx("Details: {0}", ex);
            }

            return null;
        }

        public static string[] GetCachedFiles(Folder inFolder)
        {
            if (!wasInitialized)
                return Array.Empty<string>();

            if (CurrentCache.TryGetValue(inFolder, out string[] files))
            {
                return files;
            }

            return Array.Empty<string>();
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

        public static string GetFullPathOfCachedFile(string fileName, Folder hasToBeInFolder = Folder.Any)
        {
            foreach (KeyValuePair<Folder, string[]> item in CurrentCache)
            {
                // Try to find file in cache
                string str = item.Value.FirstOrDefault(x =>
                {
                    if (hasToBeInFolder == Folder.Any)
                        return IsCachedFile(x, fileName);
                    else
                        return hasToBeInFolder.HasFlag(item.Key) && IsCachedFile(x, fileName);
                });

                if (str != null)
                    return str;
            }

            return null;
        }
        public static string GetFullPathOfCachedFileWithVersionInfo(string fileName, out FileVersionInfo fileVersionInfo, Folder hasToBeInFolder = Folder.Any)
        {
            string path = GetFullPathOfCachedFile(fileName, hasToBeInFolder);

            if (path == null)
            {
                fileVersionInfo = null;
                return null;
            }

            fileVersionInfo = FileVersionInfo.GetVersionInfo(path);
            return path;
        }

        public static bool IsFilePresent(Folder folderToLookInto, string fileName)
        {
            if (folderToLookInto == Folder.Any)
            {
                foreach (KeyValuePair<Folder, string[]> item in CurrentCache)
                {
                    if (item.Value.Any(x => IsCachedFile(x, fileName)))
                        return true;
                }
            }
            else
            {
                if (CurrentCache.TryGetValue(folderToLookInto, out string[] files))
                {
                    return files.Any(x => IsCachedFile(x, fileName));
                }
            }

            return false;
        }
        public static bool IsFilePresentWithVersionCheck(Folder folderToLookInto, string fileName, string version)
        {
            if (folderToLookInto == Folder.Any)
            {
                foreach (KeyValuePair<Folder, string[]> item in CurrentCache)
                {
                    if (item.Value.Any(x => IsCachedFile(x, fileName) && VersionHelper.DoesFileVersionMatchGivenVersionWithWildcards(x, version)))
                        return true;
                }
            }
            else
            {
                if (CurrentCache.TryGetValue(folderToLookInto, out string[] files))
                {
                    return files.Any(x => IsCachedFile(x, fileName) && VersionHelper.DoesFileVersionMatchGivenVersionWithWildcards(x, version));
                }
            }

            return false;
        }
        #endregion

    }
}
