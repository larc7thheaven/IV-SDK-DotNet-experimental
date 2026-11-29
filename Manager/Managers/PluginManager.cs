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

namespace Manager.Managers
{
    public static class PluginManager
    {

        #region Variables
        private static bool wasInitialized;

        // Lists
        public static List<FoundPlugin> ActivePlugins;

        // Copy-on-write snapshot of ActivePlugins for raising events: a plugin that throws gets unloaded (removed from the
        // list) while the event loop runs, and the UI can unload plugins from the render thread. Changes to ActivePlugins
        // happen under activePluginsLockObj and rebuild the snapshot (RebuildSnapshot).
        private static volatile FoundPlugin[] activePluginsSnapshot = new FoundPlugin[0];
        
        // Other
        private static readonly object activePluginsLockObj = new object();
        public static DateTime TimeSinceLastPluginLoad;
        #endregion

        #region Methods

        public static void Init()
        {
            if (wasInitialized)
                return;

            lock (activePluginsLockObj)
            {
                ActivePlugins = new List<FoundPlugin>();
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
                if (ActivePlugins != null)
                {
                    ActivePlugins.Clear();
                    ActivePlugins = null;
                }
                RebuildSnapshot();
            }
        }

        // Load stuff
        public static void LoadPlugins()
        {
            if (!wasInitialized)
                return;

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
            Logger.Log(string.Format("Finished loading {0} IV-SDK .NET Manager Plugin(s).", ActivePlugins.Count));

            TimeSinceLastPluginLoad = DateTime.Now;
        }

        public static bool LoadAssembly(string path)
        {
            if (!wasInitialized)
                return false;
            if (string.IsNullOrWhiteSpace(path))
                return false;

            // Get file name without extension from given path
            string fileName = Path.GetFileNameWithoutExtension(path).Replace(".plug", "");

            // Check if plugin is already loaded
            FoundPlugin foundPlugin = GetFoundPlugin(fileName);

            if (foundPlugin != null)
            {
                Logger.LogWarning(string.Format("Not loading IV-SDK .NET Manager Plugin '{0}' because it is already loaded.", fileName));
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
                        Logger.LogWarning(string.Format("Could not load IV-SDK .NET Manager Plugin '{0}' because the entry-point for the Plugin could not be found.", fileName));
                        return false;
                    }

                    // Log
                    Logger.Log(string.Format("Found IV-SDK .NET Plugin: {0}", scriptType.FullName));

                    // Create new instance of type for assembly
                    ManagerPlugin plugin = (ManagerPlugin)assembly.CreateInstance(scriptType.FullName);

                    if (plugin == null)
                    {
                        Logger.LogWarning(string.Format("An unknown error occured while trying to create new instance of IV-SDK .NET Manager Plugin '{0}'.", fileName));
                        return false;
                    }

                    // Check for plugin resource folder
                    string resourceFolderPath = string.Format("{0}\\{1}", CLR.CLRBridge.IVSDKDotNetPluginsPath, fileName);
                    if (Directory.Exists(resourceFolderPath))
                        plugin.PluginResourceFolder = resourceFolderPath;

                    // Register AssemblyResolve event
                    //script.ScriptDomain.AssemblyResolve += ScriptDomain_AssemblyResolve;

                    // Add plugin to activePlugins list.
                    lock (activePluginsLockObj)
                    {
                        ActivePlugins.Add(new FoundPlugin(fileName, path, assembly, plugin, scriptType));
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
                    Logger.LogError(string.Format("A ReflectionTypeLoadException occured while trying to load IV-SDK .NET Manager Plugin '{0}'. Details: {1}", fileName, e));
                }

#if DEBUG
                // Throw on exception when manager is a debug build and a debugger is attached
                if (Debugger.IsAttached)
                    throw;
#endif
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("An exception occured while trying to load IV-SDK .NET Manager Plugin '{0}'. Details: {1}", fileName, ex));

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
            if (ActivePlugins.Count == 0)
            {
                if (showMessage)
                    Logger.Log("There are no plugins to unload.");

                return;
            }

            // Unload plugins
            FoundPlugin[] arr = activePluginsSnapshot.Where(x => !x.ThePluginInstance.ForceNoAbort).ToArray();

            for (int i = 0; i < arr.Length; i++)
                arr[i].Abort(reason, showMessage);

            lock (activePluginsLockObj)
            {
                ActivePlugins.RemoveAll(x =>
                {
                    // Dont remove plugin from list if it cannot be aborted
                    if (x.ThePluginInstance.ForceNoAbort)
                        return false;

                    return true;
                });
                RebuildSnapshot();
            }

            // Unload plugins
            //ActivePlugins.ForEach(x => x.Abort(reason, showMessage));
            //ActivePlugins.Clear();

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

            string pluginName = target.EntryPoint.FullName;

            // Show and Log the error
            NotificationUI.ShowNotification(
                NotificationType.Error,
                DateTime.UtcNow.AddSeconds(notifySecondsVisible),
                string.Format("An error occured in IV-SDK .NET Manager Plugin {0} {1}.", pluginName, eventErrorOccuredIn),
                ex.Message,
                string.Format("ERROR_IN_PLUGIN_{0}", pluginName));

            Logger.LogError(string.Format("An error occured while processing '{0}' event for IV-SDK .NET Manager Plugin '{1}'. Unloading Plugin. Details: {2}", eventErrorOccuredIn, pluginName, ex));

            // Unload plugin
            UnloadPlugin(AbortReason.Manager, target, true);
        }

        #endregion

        #region Functions
        /// <summary>
        /// Runs the action for every loaded plugin, iterating a snapshot: plugins unloaded meanwhile (also by the action,
        /// through HandlePluginException) do not break the loop. Unloaded plugins are stopped, so their Raise* calls return.
        /// </summary>
        // Must be called with activePluginsLockObj held
        private static void RebuildSnapshot()
        {
            activePluginsSnapshot = ActivePlugins == null ? new FoundPlugin[0] : ActivePlugins.ToArray();
        }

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
            return activePluginsSnapshot.FirstOrDefault(x => string.Equals(x.FileName, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.EntryPoint.FullName, name, StringComparison.OrdinalIgnoreCase));
        }
        public static FoundPlugin GetFoundPlugin(Guid id)
        {
            if (!wasInitialized)
                return null;

            return activePluginsSnapshot.FirstOrDefault(x => x.ID == id);
        }

        public static bool UnloadPlugin(AbortReason reason, FoundPlugin plugin, bool showMessage)
        {
            if (!wasInitialized)
               return false;

            if (plugin != null)
            {
                if (showMessage)
                    Logger.Log(string.Format("Unloading Plugin {0}...", plugin.EntryPoint.FullName));

                plugin.Abort(reason, showMessage);

                bool result;
                lock (activePluginsLockObj)
                {
                    result = ActivePlugins != null && ActivePlugins.Remove(plugin);
                    RebuildSnapshot();
                }
                GC.Collect();
                return result;
            }

            return false;
        }

        public static bool SendPluginCommand(Guid sender, Guid toPlugin, string command, object[] parameters, out object result)
        {
            // Find target plugin that should receive the plugin command
            FoundPlugin target = GetFoundPlugin(toPlugin);

            if (target != null)
            {
                try
                {
                    // Try send plugin command to target plugin
                    if (target.RaisePluginCommandReceived(sender, command, parameters, out object res))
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
        public static bool SendPluginCommand(Guid sender, string toPlugin, string command, object[] parameters, out object result)
        {
            // Find target plugin that should receive the plugin command
            FoundPlugin target = GetFoundPlugin(toPlugin);

            if (target != null)
            {
                try
                {
                    // Try send plugin command to target plugin
                    if (target.RaisePluginCommandReceived(sender, command, parameters, out object res))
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
        public static void RaiseTick()
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseTick();
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "Tick", ex);
                }
            });
        }
        public static void RaiseGameLoad()
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseGameLoad();
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "GameLoad", ex);
                }
            });
        }
        public static void RaiseGameLoadPriority()
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseGameLoadPriority();
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "GameLoadPriority", ex);
                }
            });
        }
        public static void RaiseMountDevice()
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseMountDevice();
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "MountDevice", ex);
                }
            });
        }

        public static void RaiseOnImGuiGlobalRenderingEvent(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseOnImGuiGlobalRendering(devicePtr, ctx);
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "OnImGuiGlobalRendering", ex);
                }

                // The plugin itself might've changed the style of ImGui so we need to reset it for the next plugin
                UIStyles.ResetImGuiStyle();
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
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseOnShutdown();
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "OnShutdown", ex);
                }
            });
        }

        public static void RaiseOnScriptAbort(Guid scriptID)
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseOnScriptAbort(scriptID);
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "OnScriptAbort", ex);
                }
            });
        }
        public static void RaiseOnScriptLoad(Guid scriptID)
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseOnScriptLoad(scriptID);
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "OnScriptLoad", ex);
                }
            });
        }

        public static void RaiseOnBeforeScriptsAbort(Guid[] scriptIDs)
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseOnBeforeScriptsAbort(scriptIDs);
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "RaiseOnBeforeScriptsAbort", ex);
                }
            });
        }
        public static void RaiseOnAfterScriptsAbort()
        {
            if (!wasInitialized)
                return;

            ForEachPlugin(x =>
            {
                try
                {
                    x.RaiseOnAfterScriptsAbort();
                }
                catch (Exception ex)
                {
                    HandlePluginException(x, "RaiseOnAfterScriptsAbort", ex);
                }
            });
        }
        #endregion

    }
}
