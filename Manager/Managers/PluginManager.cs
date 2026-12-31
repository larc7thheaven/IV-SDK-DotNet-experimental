using IVSDKDotNet;
using IVSDKDotNet.Manager;
using Manager.Classes;
using Manager.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Manager.Classes.Plugins;

namespace Manager.Managers
{
    public static class PluginManager
    {

        #region Variables
        private static bool wasInitialized;

        // Lists
        private static List<FoundPlugin> activePlugins;

        // Copy-on-write snapshot of activePlugins for raising events: a plugin that throws gets unloaded (removed from the
        // list) while the event loop runs, and the UI can unload plugins from the render thread. Changes to activePlugins
        // happen under activePluginsLockObj and rebuild the snapshot (RebuildSnapshot).
        private static volatile FoundPlugin[] activePluginsSnapshot = new FoundPlugin[0];
        
        // Other
        private static readonly object activePluginsLockObj = new object();
        public static DateTime LastPluginLoadTime;
        #endregion

        #region Methods

        public static void Init()
        {
            if (wasInitialized)
                return;

            lock (activePluginsLockObj)
            {
                activePlugins = new List<FoundPlugin>();
                RebuildSnapshot();
            }

            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;

            lock (activePluginsLockObj)
            {
                if (activePlugins != null)
                {
                    activePlugins.Clear();
                    activePlugins = null;
                }
                RebuildSnapshot();
            }
        }

        // Load stuff
        public static void LoadPlugins()
        {
            if (!wasInitialized)
                return;
            if (!Config.AllowPluginLoading)
            {
                Logger.Log("Not loading plugins because plugin loading is disabled (AllowPluginLoading).");
                return;
            }

            if (!Directory.Exists(CLR.CLRBridge.IVSDKDotNetPluginsPath))
            {
                Directory.CreateDirectory(CLR.CLRBridge.IVSDKDotNetPluginsPath);
                return;
            }

            // Unload currently loaded IV-SDK .NET Manager plugins
            UnloadPlugins(AbortReason.Manager, false);

            // Load IV-SDK .NET Manager plugins
            string[] pluginFiles = Directory.GetFiles(CLR.CLRBridge.IVSDKDotNetPluginsPath, "*.plug.dll", SearchOption.TopDirectoryOnly).OrderBy(x => Path.GetFileName(x)).ToArray();

            for (int i = 0; i < pluginFiles.Length; i++)
                LoadAssembly(pluginFiles[i]);

            // Log
            Logger.LogEx("Finished loading {0} IV-SDK .NET Manager Plugin(s).", activePluginsSnapshot.Length);

            LastPluginLoadTime = DateTime.Now;
        }

        public static bool LoadAssembly(string path)
        {
            if (!wasInitialized)
                return false;
            if (string.IsNullOrWhiteSpace(path))
                return false;
            if (!Config.AllowPluginLoading)
            {
                Logger.LogEx("Not loading plugin {0} because plugin loading is disabled (AllowPluginLoading).", path);
                return false;
            }

            // Get file name without extension from given path
            string fileName = Path.GetFileNameWithoutExtension(path);

            // Only at the end: "my.plugin.plug" became "myin"
            const string suffix = ".plug";
            if (fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                fileName = fileName.Substring(0, fileName.Length - suffix.Length);

            // Check if plugin is already loaded
            FoundPlugin foundPlugin = GetFoundPlugin(fileName);

            if (foundPlugin != null)
            {
                Logger.LogWarningEx("Not loading IV-SDK .NET Manager Plugin '{0}' because it is already loaded.", fileName);
                return false;
            }

            // Try loading the plugin
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                {
                    // Get byte array from file stream
                    byte[] fileByteArray = Helper.GetByteArray(fs);

                    // Load the assembly into the domain
                    Assembly assembly = Assembly.Load(fileByteArray);

                    // Get the first class that inherites from the ManagerPlugin class
                    Type scriptType = assembly.GetTypes().Where(x => x.IsSubclassOf(typeof(ManagerPlugin))).FirstOrDefault();

                    // Could not find any classes that inherit the ManagerPlugin class
                    if (scriptType == null)
                    {
                        Logger.LogWarningEx("Could not load IV-SDK .NET Manager Plugin '{0}' because the entry-point for the Plugin could not be found.", fileName);
                        return false;
                    }

                    // Log
                    Logger.LogEx("Found IV-SDK .NET Plugin: {0}", scriptType.FullName);

                    // Create new instance of type for assembly
                    ManagerPlugin plugin = (ManagerPlugin)assembly.CreateInstance(scriptType.FullName);

                    if (plugin == null)
                    {
                        Logger.LogWarningEx("An unknown error occured while trying to create new instance of IV-SDK .NET Manager Plugin '{0}'.", fileName);
                        return false;
                    }

                    // Check for plugin resource folder
                    string resourceFolderPath = string.Format("{0}\\{1}", CLR.CLRBridge.IVSDKDotNetPluginsPath, fileName);
                    if (Directory.Exists(resourceFolderPath))
                        plugin.PluginResourceFolder = resourceFolderPath;

                    // Add plugin to activePlugins list.
                    lock (activePluginsLockObj)
                    {
                        activePlugins.Add(new FoundPlugin(fileName, path, assembly, plugin, scriptType));
                        RebuildSnapshot();
                    }

                    return true;
                }
            }
            catch (ReflectionTypeLoadException ex)
            {
                Exception[] exs = ex.LoaderExceptions;
                for (int i = 0; i < exs.Length; i++)
                {
                    Exception e = exs[i];
                    Logger.LogErrorEx("A ReflectionTypeLoadException occured while trying to load IV-SDK .NET Manager Plugin '{0}'. Details: {1}", fileName, e);
                }

#if DEBUG
                // Throw on exception when manager is a debug build and a debugger is attached
                if (Debugger.IsAttached)
                    throw;
#endif
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("An exception occured while trying to load IV-SDK .NET Manager Plugin '{0}'. Details: {1}", fileName, ex);

#if DEBUG
                // Throw on exception when manager is a debug build and a debugger is attached
                if (Debugger.IsAttached)
                    throw;
#endif
            }

            return false;
        }

        // Unload stuff
        public static void UnloadPlugins(AbortReason reason, bool showMessage)
        {
            if (!wasInitialized)
                return;
            if (activePluginsSnapshot.Length == 0)
            {
                if (showMessage)
                    Logger.Log("There are no plugins to unload.");

                return;
            }

            // Same rule as everywhere else: ForceNoAbort plugins are only unloaded by the manager itself (reload, shutdown)
            FoundPlugin[] toUnload = activePluginsSnapshot.Where(x => x.CanBeAborted(reason, false)).ToArray();
            HashSet<FoundPlugin> unloaded = new HashSet<FoundPlugin>();

            for (int i = 0; i < toUnload.Length; i++)
            {
                if (toUnload[i].Abort(reason, showMessage))
                    unloaded.Add(toUnload[i]);
            }

            lock (activePluginsLockObj)
            {
                if (activePlugins == null) // Shutdown ran meanwhile
                    return;

                activePlugins.RemoveAll(unloaded.Contains);
                RebuildSnapshot();
            }

            // Force garbage collection
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        // Other
        public static void HandlePluginException(FoundPlugin target, string eventErrorOccuredIn, Exception ex, bool isInternalEvent = false, double notifySecondsVisible = 6.0d)
        {
            if (!wasInitialized)
                return;

            // Stop plugin so it doesn't raise any events anymore
            target.Stop();

            // EntryPoint is null once the plugin was unloaded (it may fault again from an event that was already running)
            string pluginName = target.GetEntryPointName() ?? target.FileName ?? "UNKNOWN";

            // Show and Log the error
            UserNotices.Notify(
                NotificationType.Error,
                notifySecondsVisible,
                string.Format("An error occured in IV-SDK .NET Manager Plugin {0} {1}.", pluginName, eventErrorOccuredIn),
                ex.Message,
                string.Format("ERROR_IN_PLUGIN_{0}", pluginName));

            Logger.LogErrorEx("An error occured while processing '{0}' event for IV-SDK .NET Manager Plugin '{1}'. Unloading Plugin. Details: {2}", eventErrorOccuredIn, pluginName, ex);

            // Unload plugin
            UnloadPlugin(AbortReason.Manager, target, true);
        }

        #endregion

        #region Functions
        // Must be called with activePluginsLockObj held
        private static void RebuildSnapshot()
        {
            activePluginsSnapshot = activePlugins == null ? new FoundPlugin[0] : activePlugins.ToArray();
        }

        /// <summary>
        /// Runs the action for every loaded plugin, iterating a snapshot: plugins unloaded meanwhile (also by the action,
        /// through HandlePluginException) do not break the loop. Unloaded plugins are stopped, so their Raise* calls return.
        /// </summary>
        private static void ForEachPlugin(Action<FoundPlugin> action)
        {
            FoundPlugin[] arr = activePluginsSnapshot;
            for (int i = 0; i < arr.Length; i++)
                action(arr[i]);
        }

        internal static FoundPlugin[] GetActivePluginsSnapshot()
        {
            return activePluginsSnapshot;
        }
        public static int GetActivePluginsCount()
        {
            if (!wasInitialized)
                return 0;

            return activePluginsSnapshot.Length;
        }

        public static FoundPlugin GetFoundPlugin(string name)
        {
            if (!wasInitialized)
                return null;
            if (string.IsNullOrWhiteSpace(name))
                return null;

            // Ordinal: ToLower() depends on the system culture (Turkish 'I' -> dotless 'ı' did not match)
            // A plugin that is being unloaded is still in the snapshot while its EntryPoint is already null
            return activePluginsSnapshot.FirstOrDefault(x => string.Equals(x.FileName, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.GetEntryPointName(), name, StringComparison.OrdinalIgnoreCase));
        }
        public static FoundPlugin GetFoundPlugin(Guid id)
        {
            if (!wasInitialized)
                return null;
            // An unloaded plugin reports Guid.Empty as its ID
            if (id == Guid.Empty)
                return null;

            return activePluginsSnapshot.FirstOrDefault(x => x.ID == id);
        }

        public static bool UnloadPlugin(AbortReason reason, FoundPlugin plugin, bool showMessage, bool forceAbort = false)
        {
            if (!wasInitialized)
               return false;

            if (plugin != null)
            {
                if (showMessage)
                    Logger.LogEx("Unloading Plugin {0}...", plugin.GetEntryPointName() ?? plugin.FileName);

                // A plugin that refuses (ForceNoAbort) keeps running, so it must stay in the list too
                if (!plugin.Abort(reason, showMessage, forceAbort))
                    return false;

                bool result;
                lock (activePluginsLockObj)
                {
                    result = activePlugins != null && activePlugins.Remove(plugin);
                    RebuildSnapshot();
                }
                GC.Collect();
                return result;
            }

            return false;
        }

        public static bool SendPluginCommand(bool isSenderAPlugin, Guid sender, Guid toPlugin, string command, object[] parameters, out object result)
        {
            return SendPluginCommand(isSenderAPlugin, sender, GetFoundPlugin(toPlugin), command, parameters, out result);
        }
        public static bool SendPluginCommand(bool isSenderAPlugin, Guid sender, string toPlugin, string command, object[] parameters, out object result)
        {
            return SendPluginCommand(isSenderAPlugin, sender, GetFoundPlugin(toPlugin), command, parameters, out result);
        }

        /// <summary>
        /// Raises PluginCommandReceived on <paramref name="target"/>; false when it is null, not ready or threw.
        /// The receiving plugin gets the sending plugin only when <paramref name="isSenderAPlugin"/> is true (scripts are passed as null).
        /// </summary>
        private static bool SendPluginCommand(bool isSenderAPlugin, Guid sender, FoundPlugin target, string command, object[] parameters, out object result)
        {
            if (target != null)
            {
                try
                {
                    FoundPlugin senderPlugin = isSenderAPlugin ? GetFoundPlugin(sender) : null;
                    if (target.RaisePluginCommandReceived(senderPlugin, command, parameters, out object res))
                    {
                        result = res;
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    HandlePluginException(target, "PluginCommandReceived", ex);
                }
            }

            result = null;
            return false;
        }
        #endregion

        #region Raisers
        /// <summary>
        /// Raises an event on every loaded plugin. An exception from one plugin goes to <see cref="HandlePluginException"/>
        /// and the remaining plugins still get the event.
        /// </summary>
        private static void RaiseOnAll(string eventName, Action<FoundPlugin> raise)
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    raise(x);
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, eventName, ex);
                }
            });
        }

        public static void RaiseTick()
        {
            RaiseOnAll("Tick", x => x.RaiseTick());
        }
        public static void RaiseGameLoad()
        {
            RaiseOnAll("GameLoad", x => x.RaiseGameLoad());
        }
        public static void RaiseGameLoadPriority()
        {
            RaiseOnAll("GameLoadPriority", x => x.RaiseGameLoadPriority());
        }
        public static void RaiseMountDevice()
        {
            RaiseOnAll("MountDevice", x => x.RaiseMountDevice());
        }

        public static void RaiseOnImGuiGlobalRenderingEvent(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            RaiseOnAll("OnImGuiGlobalRendering", x =>
            {
                try
                {
                    x.RaiseOnImGuiGlobalRendering(devicePtr, ctx);
                }
                finally
                {
                    // The plugin itself might've changed the style of ImGui so we need to reset it for the next plugin
                    UIStyles.ResetImGuiStyle();
                }
            });
        }
        public static void RaiseOnImGuiManagerRenderingEvent(FoundPlugin plugin, IntPtr devicePtr)
        {
            if (!wasInitialized)
                return;
            if (plugin == null)
                return;

            try
            {
                plugin.RaiseOnImGuiManagerRendering(devicePtr);
            }
            catch (Exception ex)
            {
                HandlePluginException(plugin, "OnImGuiManagerRendering", ex);
            }
        }

        public static void RaiseOnShutdown()
        {
            RaiseOnAll("OnShutdown", x => x.RaiseOnShutdown());
        }

        public static void RaiseOnScriptAbort(Guid scriptID)
        {
            RaiseOnAll("OnScriptAbort", x => x.RaiseOnScriptAbort(scriptID));
        }
        public static void RaiseOnScriptLoad(Guid scriptID)
        {
            RaiseOnAll("OnScriptLoad", x => x.RaiseOnScriptLoad(scriptID));
        }

        public static void RaiseOnBeforeScriptsAbort(Guid[] scriptIDs)
        {
            RaiseOnAll("OnBeforeScriptsAbort", x => x.RaiseOnBeforeScriptsAbort(scriptIDs));
        }
        public static void RaiseOnAfterScriptsAbort()
        {
            RaiseOnAll("OnAfterScriptsAbort", x => x.RaiseOnAfterScriptsAbort());
        }
        #endregion

    }
}
