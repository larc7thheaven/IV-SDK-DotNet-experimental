using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Threading;

using IVSDKDotNet;
using IVSDKDotNet.Manager;

namespace Manager.Classes.Plugins
{
    internal class FoundPlugin
    {
        #region Variables and Properties
        public readonly string FileName;
        public readonly string FullPath;
        public readonly Assembly TheAssembly;
        public readonly Type EntryPoint;

        /// <summary>Null once the plugin was unloaded.</summary>
        public ManagerPlugin ThePluginInstance { get; private set; }

        private bool wasOnFirstD3D9FrameRaised;
        private volatile bool running;

        // 1 once an unload of this plugin started; a second (concurrent or later) unload then does nothing
        private int unloadStarted;

        public Guid ID
        {
            get
            {
                // Read once: another thread can unload the plugin meanwhile
                return ThePluginInstance?.ID ?? Guid.Empty;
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

            running = true;
        }
        #endregion

        #region Raisers
        // The other events have nothing to add: PluginManager raises them on ThePluginInstance
        public void RaiseOnImGuiGlobalRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            // Raise on first D3D9 frame event
            if (!wasOnFirstD3D9FrameRaised)
            {
                ThePluginInstance.RaiseOnFirstD3D9Frame(devicePtr);

                wasOnFirstD3D9FrameRaised = true;
            }

            ThePluginInstance.RaiseOnImGuiGlobalRendering(devicePtr, ctx);
        }
        #endregion

        #region Methods
        /// <returns>False when the plugin refuses this unload (see <see cref="CanBeUnloaded"/>) and keeps running; otherwise true.</returns>
        /// <param name="forceUnload">Also unloads a plugin that set ForceNoAbort.</param>
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
        public bool Unload(AbortReason reason, bool showMessage, bool forceUnload = false)
        {
            string pluginName = GetEntryPointName();

            if (!CanBeUnloaded(forceUnload))
            {
                Logger.LogWarningEx("Plugin {0} was not unloaded, because it does not allow that (ForceNoAbort).", pluginName);
                return false;
            }

            // An exception handler, the UI and shutdown can all unload the same plugin; only the first one does the work
            if (Interlocked.Exchange(ref unloadStarted, 1) != 0)
                return true;

            // No other event reaches the plugin from here on
            Stop();

            // Raise Uninitialize event. The plugin's own code: if it throws, the unload still has to finish
            // (and must not stop other plugins from unloading or reach the game)
            try
            {
                ThePluginInstance.RaiseUninitialize();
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

            ThePluginInstance = null;
            return true;
        }
        public void Stop()
        {
            running = false;
        }

        /// <summary>The full name of the plugin class.</summary>
        public string GetEntryPointName()
        {
            return EntryPoint.FullName;
        }
        #endregion

        #region Functions
        /// <summary>Gets if the plugin gets events: it does until a fault or an unload stops it.</summary>
        public bool IsReady()
        {
            return running;
        }

        /// <summary>See <see cref="ManagerPlugin.AllowReceiveCommandsFromScripts"/>.</summary>
        public bool AllowsCommandsFromScripts => ThePluginInstance?.AllowReceiveCommandsFromScripts ?? false;

        public bool CanBeUnloaded(bool forceUnload)
        {
            // Never created, or already unloaded: nothing refuses
            if (ThePluginInstance == null)
                return true;

            return forceUnload || !ThePluginInstance.ForceNoAbort;
        }
        #endregion
    }
}
