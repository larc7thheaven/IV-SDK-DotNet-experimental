using System;
using System.Reflection;
using System.Threading;

using IVSDKDotNet;
using IVSDKDotNet.Manager;

using Manager.Managers;

namespace Manager.Classes.Plugins
{
    internal class FoundPlugin
    {
        #region Variables and Properties
        // Script stuff
        public string FileName;
        public string FullPath;
        public bool HasOnFirstD3D9FrameEventBeenRaised;

        public Assembly TheAssembly;
        public ManagerPlugin ThePluginInstance;

        // Types
        public Type EntryPoint;

        // Other
        public volatile bool Running;

        // 1 once an abort of this plugin started; a second (concurrent or later) abort then does nothing
        private int unloadStarted;

        // Properties
        public Guid ID
        {
            get
            {
                if (ThePluginInstance == null)
                    return Guid.Empty;

                return ThePluginInstance.ID;
            }
        }
        #endregion

        #region Constructor
        public FoundPlugin(string fileName, string fullPath, Assembly theAssembly, ManagerPlugin pluginInstance, Type entryPoint)
        {
            FileName = fileName;
            FullPath = fullPath;
            TheAssembly = theAssembly;
            ThePluginInstance = pluginInstance;
            EntryPoint = entryPoint;

            Running = true;
        }
        #endregion

        #region Raisers
        // Called by PluginManager.RaiseOn, which checks that the plugin is ready
        public void RaiseUninitialize()
        {
            ThePluginInstance?.RaiseUninitialize();
        }

        public void RaiseTick() => ThePluginInstance.RaiseTick();
        public void RaiseGameLoad() => ThePluginInstance.RaiseGameLoad();
        public void RaiseGameLoadPriority() => ThePluginInstance.RaiseGameLoadPriority();
        public void RaiseMountDevice() => ThePluginInstance.RaiseMountDevice();

        public void RaiseOnImGuiGlobalRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            // Raise on first D3D9 frame event
            if (!HasOnFirstD3D9FrameEventBeenRaised)
            {
                ThePluginInstance.RaiseOnFirstD3D9Frame(devicePtr);

                HasOnFirstD3D9FrameEventBeenRaised = true;
            }

            ThePluginInstance.RaiseOnImGuiGlobalRendering(devicePtr, ctx);
        }
        public void RaiseOnImGuiManagerRendering(IntPtr devicePtr) => ThePluginInstance.RaiseOnImGuiManagerRendering(devicePtr);

        public void RaiseOnShutdown() => ThePluginInstance.RaiseOnShutdown(this, EventArgs.Empty);

        public void RaiseOnScriptAbort(Guid scriptID) => ThePluginInstance.RaiseOnScriptAbort(scriptID);
        public void RaiseOnScriptLoad(Guid scriptID) => ThePluginInstance.RaiseOnScriptLoad(scriptID);

        public void RaiseOnBeforeScriptsAbort(Guid[] scriptIDs) => ThePluginInstance.RaiseOnBeforeScriptsAbort(scriptIDs);
        public void RaiseOnAfterScriptsAbort() => ThePluginInstance.RaiseOnAfterScriptsAbort();

        /// <param name="senderPlugin">The plugin that sent the command, or null when a script sent it.</param>
        public bool RaisePluginCommandReceived(FoundPlugin senderPlugin, string command, object[] args, out object result)
        {
            result = ThePluginInstance.RaisePluginCommandReceived(senderPlugin?.ThePluginInstance, args, command);
            return true;
        }
        #endregion

        #region Methods
        /// <returns>False when the plugin refuses this unload (see <see cref="CanBeUnloaded"/>) and keeps running; otherwise true.</returns>
        public bool Unload(AbortReason reason, bool showMessage, bool forceAbort = false)
        {
            string pluginName = GetEntryPointName() ?? FileName;

            if (!CanBeUnloaded(reason, forceAbort))
            {
                Logger.LogDebugEx("Plugin {0} will not be unloaded as it is set to ForceNoAbort.", pluginName);
                return false;
            }

            // An exception handler, the UI and shutdown can all unload the same plugin; only the first one does the work
            if (Interlocked.Exchange(ref unloadStarted, 1) != 0)
                return true;

            // Disable the functionality to raise any script events (Except for the Uninitialize event)
            Stop();

            // Raise Uninitialize event. The plugin's own code: if it throws, the unload still has to finish
            // (and must not stop other plugins from unloading or reach the game)
            try
            {
                RaiseUninitialize();
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Plugin {0} threw in Uninitialize; it is unloaded anyway. Details: {1}", pluginName, ex);
            }

            if (showMessage)
            {
                switch (reason)
                {
                    case AbortReason.Manual:
                    case AbortReason.Console:
                    case AbortReason.API:
                        Logger.LogEx("IV-SDK .NET Manager plugin '{0}' was successfully unloaded by user.", pluginName);
                        break;
                    case AbortReason.Script:
                        Logger.LogEx("IV-SDK .NET Manager plugin '{0}' was successfully unloaded by itself.", pluginName);
                        break;
                    case AbortReason.Manager:
                        Logger.LogEx("Manager successfully unloaded plugin '{0}'.", pluginName);
                        break;
                }
            }

            MinHookManager.DetachAssembly(TheAssembly);

            FileName = null;
            FullPath = null;
            TheAssembly = null;
            ThePluginInstance = null;
            EntryPoint = null;
            return true;
        }
        public void Stop()
        {
            Running = false;
        }

        /// <summary>Gets if an unload of this plugin started (it may still be running on another thread).</summary>
        public bool WasUnloadStarted()
        {
            return Volatile.Read(ref unloadStarted) != 0;
        }
        /// <summary>The entry point's full name, or null once the plugin was unloaded.</summary>
        public string GetEntryPointName()
        {
            return EntryPoint?.FullName;
        }
        #endregion

        #region Functions
        /// <summary>
        /// Gets if the <see cref="ManagerPlugin"/> is ready so their events can be executed.
        /// </summary>
        /// <returns>True if the <see cref="ManagerPlugin"/> is ready. Otherwise false.</returns>
        public bool IsReady()
        {
            return Running;
        }

        /// <summary>See <see cref="ManagerPlugin.AllowReceiveCommandsFromScripts"/>.</summary>
        public bool AllowsCommandsFromScripts => ThePluginInstance?.AllowReceiveCommandsFromScripts ?? false;

        public bool CanBeUnloaded(AbortReason reason, bool forceAbort)
        {
            // Never created, or already unloaded: nothing refuses
            if (ThePluginInstance == null)
                return true;

            // Only the manager itself may unload a ForceNoAbort plugin
            return forceAbort || !ThePluginInstance.ForceNoAbort || reason == AbortReason.Manager;
        }
        #endregion
    }
}
