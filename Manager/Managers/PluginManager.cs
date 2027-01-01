using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security;

using IVSDKDotNet;
using IVSDKDotNet.Manager;

using Manager.Classes;
using Manager.Classes.Plugins;
using Manager.UI;

namespace Manager.Managers
{
    internal static class PluginManager
    {

        #region Variables
        private static bool wasInitialized;

        private static readonly SnapshotList<FoundPlugin> activePlugins = new SnapshotList<FoundPlugin>();
        public static DateTime LastPluginLoadTime { get; private set; }
        #endregion

        #region Methods

        public static void Init()
        {
            if (wasInitialized)
                return;

            activePlugins.Open();
            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;

            activePlugins.Close();
        }

        private static void ThrowIfNotInitialized(string caller)
        {
            if (!wasInitialized)
                throw new InvalidOperationException("PluginManager." + caller + " was called before PluginManager.Init() or after PluginManager.Shutdown().");
        }

        public static void LoadPlugins()
        {
            ThrowIfNotInitialized(nameof(LoadPlugins));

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

            Logger.LogEx("Finished loading {0} IV-SDK .NET Manager Plugin(s).", activePlugins.Snapshot.Length);

            LastPluginLoadTime = DateTime.Now;
        }

        public static bool LoadAssembly(string path)
        {
            ThrowIfNotInitialized(nameof(LoadAssembly));

            if (string.IsNullOrWhiteSpace(path))
                return false;
            if (!Config.AllowPluginLoading)
            {
                Logger.LogEx("Not loading plugin {0} because plugin loading is disabled (AllowPluginLoading).", path);
                return false;
            }

            // MyPlugin.plug.dll -> MyPlugin
            string fileName = Path.GetFileNameWithoutExtension(path);
            const string suffix = ".plug";
            if (fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                fileName = fileName.Substring(0, fileName.Length - suffix.Length);

            if (GetFoundPlugin(fileName) != null)
            {
                Logger.LogWarningEx("Not loading IV-SDK .NET Manager Plugin '{0}' because it is already loaded.", fileName);
                return false;
            }

            try
            {
                Assembly assembly = Assembly.Load(File.ReadAllBytes(path)); // from memory, so the file can be replaced while the game runs
                Type entryPoint = assembly.GetTypes().FirstOrDefault(x => x.IsSubclassOf(typeof(ManagerPlugin)));

                if (entryPoint == null)
                {
                    Logger.LogWarningEx("Could not load IV-SDK .NET Manager Plugin '{0}' because the entry-point for the Plugin could not be found.", fileName);
                    return false;
                }

                Logger.LogEx("Found IV-SDK .NET Plugin: {0}", entryPoint.FullName);

                return RegisterPlugin(fileName, path, entryPoint);
            }
            catch (Exception ex)
            {
                AssemblyLoadErrors.Log("IV-SDK .NET Manager Plugin", fileName, ex);

#if DEBUG
                if (Debugger.IsAttached)
                    throw;
#endif
                return false;
            }
        }

        /// <summary>Creates the plugin and adds it to the active ones. The caller handles an exception of its constructor.</summary>
        internal static bool RegisterPlugin(string fileName, string path, Type entryPoint)
        {
            ManagerPlugin plugin = (ManagerPlugin)Activator.CreateInstance(entryPoint);

            string resourceFolderPath = Path.Combine(CLR.CLRBridge.IVSDKDotNetPluginsPath, fileName);
            if (Directory.Exists(resourceFolderPath))
                plugin.PluginResourceFolder = resourceFolderPath;

            return activePlugins.Add(new FoundPlugin(fileName, path, entryPoint.Assembly, plugin, entryPoint));
        }

        // Unload stuff
        public static void UnloadPlugins(AbortReason reason, bool showMessage)
        {
            if (!wasInitialized)
                return;
            if (activePlugins.Snapshot.Length == 0)
            {
                if (showMessage)
                    Logger.Log("There are no plugins to unload.");

                return;
            }

            // ForceNoAbort plugins are only unloaded by the manager itself (reload, shutdown)
            FoundPlugin[] toUnload = activePlugins.Snapshot.Where(x => x.CanBeUnloaded(reason, false)).ToArray();
            HashSet<FoundPlugin> unloaded = new HashSet<FoundPlugin>();

            for (int i = 0; i < toUnload.Length; i++)
            {
                if (toUnload[i].Unload(reason, showMessage))
                    unloaded.Add(toUnload[i]);
            }

            activePlugins.RemoveWhere(unloaded.Contains);

            // Force garbage collection
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        // Other
        public static void HandlePluginException(FoundPlugin target, string eventErrorOccuredIn, Exception ex)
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
                6d,
                string.Format("An error occured in IV-SDK .NET Manager Plugin {0} {1}.", pluginName, eventErrorOccuredIn),
                ex.Message,
                string.Format("ERROR_IN_PLUGIN_{0}", pluginName));

            Logger.LogErrorEx("An error occured while processing '{0}' event for IV-SDK .NET Manager Plugin '{1}'. Unloading Plugin. Details: {2}", eventErrorOccuredIn, pluginName, ex);

            UnloadPlugin(target, AbortReason.Manager, showMessage: true);
        }

        #endregion

        #region Functions
        /// <summary>
        /// Runs the action for every loaded plugin, iterating a snapshot: plugins unloaded meanwhile (also by the action,
        /// through HandlePluginException) do not break the loop. Unloaded plugins are stopped, so RaiseOn skips them.
        /// </summary>
        private static void ForEachPlugin(Action<FoundPlugin> action)
        {
            foreach (FoundPlugin plugin in activePlugins.Snapshot)
                action(plugin);
        }

        internal static FoundPlugin[] GetActivePluginsSnapshot()
        {
            return activePlugins.Snapshot;
        }
        public static int GetActivePluginsCount()
        {
            if (!wasInitialized)
                return 0;

            return activePlugins.Snapshot.Length;
        }

        public static FoundPlugin GetFoundPlugin(string name)
        {
            if (!wasInitialized)
                return null;
            if (string.IsNullOrWhiteSpace(name))
                return null;

            // A plugin that is being unloaded is still in the snapshot while its EntryPoint is already null
            return activePlugins.Snapshot.FirstOrDefault(x => string.Equals(x.FileName, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(x.GetEntryPointName(), name, StringComparison.OrdinalIgnoreCase));
        }
        public static FoundPlugin GetFoundPlugin(Guid id)
        {
            if (!wasInitialized)
                return null;
            // An unloaded plugin reports Guid.Empty as its ID
            if (id == Guid.Empty)
                return null;

            return activePlugins.Snapshot.FirstOrDefault(x => x.ID == id);
        }

        public static bool UnloadPlugin(FoundPlugin plugin, AbortReason reason, bool showMessage, bool forceAbort = false)
        {
            if (!wasInitialized || plugin == null)
                return false;

            if (showMessage)
                Logger.LogEx("Unloading Plugin {0}...", plugin.GetEntryPointName() ?? plugin.FileName);

            // A plugin that refuses (ForceNoAbort) keeps running, so it must stay in the list too
            if (!plugin.Unload(reason, showMessage, forceAbort))
                return false;

            bool wasActive = activePlugins.Remove(plugin);
            GC.Collect();
            return wasActive;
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
        /// Raises PluginCommandReceived on <paramref name="target"/>; false when it is null, not ready, threw or does not accept commands from scripts.
        /// The receiving plugin gets the sending plugin only when <paramref name="isSenderAPlugin"/> is true (scripts are passed as null).
        /// </summary>
        private static bool SendPluginCommand(bool isSenderAPlugin, Guid sender, FoundPlugin target, string command, object[] parameters, out object result)
        {
            bool wasHandled = false;
            object commandResult = null;

            FoundPlugin senderPlugin = isSenderAPlugin ? GetFoundPlugin(sender) : null;

            if (target != null && senderPlugin == null && !target.AllowsCommandsFromScripts)
            {
                Logger.LogWarningEx("Plugin {0} did not get the command '{1}': it does not accept commands from scripts (AllowReceiveCommandsFromScripts).", target.GetEntryPointName() ?? target.FileName, command);
            }
            else if (target != null)
            {
                RaiseOn(target, "PluginCommandReceived", x => wasHandled = x.RaisePluginCommandReceived(senderPlugin, command, parameters, out commandResult));
            }

            result = commandResult;
            return wasHandled;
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

            ForEachPlugin(x => RaiseOn(x, eventName, raise));
        }
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
        private static void RaiseOn(FoundPlugin plugin, string eventName, Action<FoundPlugin> raise)
        {
            if (!plugin.IsReady()) // unloaded, or being unloaded
                return;

            try
            {
                raise(plugin);
            }
            catch (Exception ex)
            {
                HandlePluginException(plugin, eventName, ex);
            }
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

        public static void RaiseOnImGuiGlobalRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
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
                    ImGuiStyleReset.Apply();
                }
            });
        }
        public static void RaiseOnImGuiManagerRendering(FoundPlugin plugin, IntPtr devicePtr)
        {
            if (wasInitialized && plugin != null)
                RaiseOn(plugin, "OnImGuiManagerRendering", x => x.RaiseOnImGuiManagerRendering(devicePtr));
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
