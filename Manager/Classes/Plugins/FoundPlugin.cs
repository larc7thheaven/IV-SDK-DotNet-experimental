using System;
using System.Reflection;
using System.Threading;

using IVSDKDotNet;
using IVSDKDotNet.Manager;

using Manager.Managers;

namespace Manager.Classes.Plugins
{
    public class FoundPlugin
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

        // Dear ImGui
        //public List<IntPtr> Textures;

        // Other
        public volatile bool Running;

        // 1 once an abort of this plugin started; a second (concurrent or later) abort then does nothing
        private int abortStarted;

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
        public void RaiseUninitialize()
        {
            ThePluginInstance?.RaiseUninitialize();
        }

        public void RaiseTick()
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseTick();
        }
        public void RaiseGameLoad()
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseGameLoad();
        }
        public void RaiseGameLoadPriority()
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseGameLoadPriority();
        }
        public void RaiseMountDevice()
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseMountDevice();
        }

        public void RaiseOnImGuiGlobalRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            if (!IsReady())
                return;

            // Raise on first D3D9 frame event
            if (!HasOnFirstD3D9FrameEventBeenRaised)
            {
                ThePluginInstance.RaiseOnFirstD3D9Frame(devicePtr);

                HasOnFirstD3D9FrameEventBeenRaised = true;
            }

            ThePluginInstance.RaiseOnImGuiGlobalRendering(devicePtr, ctx);
        }
        public void RaiseOnImGuiManagerRendering(IntPtr devicePtr)
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseOnImGuiManagerRendering(devicePtr);
        }

        public void RaiseOnShutdown()
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseOnShutdown(this, EventArgs.Empty);
        }

        public void RaiseOnScriptAbort(Guid scriptID)
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseOnScriptAbort(scriptID);
        }
        public void RaiseOnScriptLoad(Guid scriptID)
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseOnScriptLoad(scriptID);
        }

        public void RaiseOnBeforeScriptsAbort(Guid[] scriptIDs)
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseOnBeforeScriptsAbort(scriptIDs);
        }
        public void RaiseOnAfterScriptsAbort()
        {
            if (!IsReady())
                return;

            ThePluginInstance.RaiseOnAfterScriptsAbort();
        }

        /// <param name="senderPlugin">The plugin that sent the command, or null when a script sent it.</param>
        public bool RaisePluginCommandReceived(FoundPlugin senderPlugin, string command, object[] args, out object result)
        {
            if (!IsReady())
            {
                result = null;
                return false;
            }

            result = ThePluginInstance.RaisePluginCommandReceived(senderPlugin?.ThePluginInstance, args, command);
            return true;
        }
        #endregion

        #region Methods
        /// <returns>False when the plugin refuses this abort (see <see cref="CanBeAborted"/>) and keeps running; otherwise true.</returns>
        public bool Abort(AbortReason reason, bool showMessage, bool forceAbort = false)
        {
            string pluginName = GetEntryPointName() ?? FileName;

            if (!CanBeAborted(reason, forceAbort))
            {
                Logger.LogDebugEx("Plugin {0} will not be unloaded as it is set to force no abort.", pluginName);
                return false;
            }

            // An exception handler, the UI and shutdown can all unload the same plugin; only the first one does the work
            if (Interlocked.Exchange(ref abortStarted, 1) != 0)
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

            // Log
            if (showMessage)
            {
                switch (reason)
                {
                    case AbortReason.Manual:
                        Logger.LogEx("IV-SDK .NET Manager plugin '{0}' was successfully aborted by user.", pluginName);
                        break;
                    case AbortReason.Script:
                        Logger.LogEx("IV-SDK .NET Manager plugin '{0}' was successfully aborted by itself.", pluginName);
                        break;
                    case AbortReason.Manager:
                        Logger.LogEx("Manager successfully aborted plugin '{0}'.", pluginName);
                        break;
                }
            }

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
        public bool WasAbortStarted()
        {
            return Volatile.Read(ref abortStarted) != 0;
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

        public bool CanBeAborted(AbortReason reason, bool forceAbort)
        {
            // Never created, or already unloaded: nothing refuses
            if (ThePluginInstance == null)
                return true;

            if (!forceAbort)
            {
                if (!ThePluginInstance.ForceNoAbort)
                    return true;

                // Only allow abort when manager wants to
                return reason == AbortReason.Manager;
            }

            return true;
        }
        #endregion
    }
}
