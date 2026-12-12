using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using Newtonsoft.Json;

using IVSDKDotNet;
using IVSDKDotNet.Native;
using IVSDKDotNet.Attributes;

using Manager.Classes.Json.Script;
using Manager.Managers;

namespace Manager.Classes.Scripts
{
    /// <summary>
    /// A script the manager loaded, with the lifecycle both script kinds share (file info, console commands, phone numbers,
    /// textures, abort). <see cref="IVSDKDotNetFoundScript"/> and <see cref="SHDNFoundScript"/> implement what differs.
    /// </summary>
    public abstract class FoundScript
    {

        #region Variables and Properties
        // Script stuff
        public ScriptFileInfo TheFileInfo;

        // Assembly stuff
        protected readonly Assembly theAssembly;
        public Type EntryPoint;
        protected object theScriptObject;
        private bool wasConstructed;

        // Public Fields
        public FieldInfo[] EntryPointPublicFields;
        public List<FieldInfo[]> OtherPublicFields;

        // Lists
        public Dictionary<string, Action<string[]>> ConsoleCommands;
        public Dictionary<string, BoundPhoneNumber> BoundPhoneNumbers;

        // Direct3D9
        public List<IntPtr> Textures;

        // Manager
        public bool PublicFieldsWindowOpen;

        // Thread
        public int ThreadID = -1;

        // Other
        public bool Running;

        /// <summary>
        /// Set when the script was removed from the ScriptManager's active scripts (aborted). Loops over a snapshot skip such scripts.
        /// </summary>
        internal volatile bool RemovedFromManager;

        // Properties
        public Guid ID => theScriptObject == null ? Guid.Empty : GetScriptID();

        public abstract ScriptType ScriptType { get; }
        public bool IsScriptHookDotNetScript => ScriptType == ScriptType.ScriptHookDotNet;
        public bool IsIVSDKDotNetScript => ScriptType == ScriptType.IVSDKDotNet;
        #endregion

        #region Constructor
        protected FoundScript(ScriptFileInfo fileInfo, Assembly assembly, Type entryPoint)
        {
            TheFileInfo = fileInfo;
            theAssembly = assembly;
            EntryPoint = entryPoint;

            // Lists
            // Initializing all lists with a Capacity of 8 so they don't need to resize for every new item that is added to them (Aslong as they don't reach the set Capacity).
            ConsoleCommands = new Dictionary<string, Action<string[]>>(8);
            BoundPhoneNumbers = new Dictionary<string, BoundPhoneNumber>(8);
            Textures = new List<IntPtr>(8);
        }
        #endregion

        #region Per-kind behaviour
        /// <summary>The ID of the constructed script object.</summary>
        protected abstract Guid GetScriptID();
        /// <summary>Creates the script object. Called once by <see cref="ConstructScript"/>; false when construction failed.</summary>
        protected abstract bool Construct();
        protected abstract void SaveSettingsFile();
        protected abstract void DisposeScript();
        protected abstract void OnKeyDown(object sender, KeyEventArgs e);
        protected abstract void OnKeyUp(object sender, KeyEventArgs e);
        protected abstract object OnScriptCommandReceived(Guid sender, string command, object[] args);
        protected abstract void OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx);
        #endregion

        #region Raisers
        // Events only IV-SDK .NET scripts have. ScriptHookDotNet scripts ignore them.
        public virtual void RaiseInitialized() { }
        public virtual void RaiseUninitialize() { }
        public virtual void RaiseGameLoad() { }
        public virtual void RaiseGameLoadPriority() { }
        public virtual void RaiseMountDevice() { }
        public virtual void RaiseDrawing() { }
        public virtual void RaiseProcessCamera() { }
        public virtual void RaiseProcessAutomobile(UIntPtr vehPtr) { }
        public virtual void RaiseProcessPad(UIntPtr padPtr) { }
        public virtual void RaiseIngameStartup() { }

        // Events only ScriptHookDotNet scripts have
        public virtual void RaiseThreadedTick() { }
        public virtual void RaiseOnConsoleCommand(string command, string[] args) { }

        // Both kinds
        public abstract void RaiseTick();

        public void RaiseBoundPhoneNumberAction(string number)
        {
            if (BoundPhoneNumbers.TryGetValue(number, out BoundPhoneNumber num))
                num.DialedAction?.Invoke();
        }
        public void RaiseKeyDown(object sender, KeyEventArgs e)
        {
            if (IsReady())
                OnKeyDown(sender, e);
        }
        public void RaiseKeyUp(object sender, KeyEventArgs e)
        {
            if (IsReady())
                OnKeyUp(sender, e);
        }
        public bool RaiseScriptCommandReceived(Guid sender, string command, object[] args, out object result)
        {
            if (!IsReady())
            {
                result = null;
                return false;
            }

            result = OnScriptCommandReceived(sender, command, args);
            return true;
        }
        public void RaiseOnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            if (IsReady())
                OnImGuiRendering(devicePtr, ctx);
        }
        #endregion

        #region Methods
        /// <returns>False when the script refuses this abort (see <see cref="CanBeAborted"/>) and keeps running; true otherwise, also for a script that was never constructed.</returns>
        public bool Abort(AbortReason reason, bool showMessage, bool forceAbort = false)
        {
            if (!WasConstructed())
                return true;

            if (!CanBeAborted(reason, forceAbort))
            {
                Logger.LogDebugEx("Script {0} will not be aborted as it is set to force no abort.", EntryPoint.FullName);
                return false;
            }

            // Reset some stuff
            PublicFieldsWindowOpen = false;

            // Stop thread
            if (ThreadID != -1)
                ThreadManager.TryShutdownThread(ThreadID);

            // Stop active script tasks
            ScriptManager.AbortScriptTasks(ID);

            // Disable the functionality to raise any script events (Except for the Uninitialize event)
            Stop();

            // Raise Uninitialize event
            RaiseUninitialize();

            // Save script settings file
            SaveSettingsFile();

            // Delete all console commands registered by this script
            ConsoleCommands.Clear();

            // Delete all phone numbers registered by this script
            BoundPhoneNumbers.Clear();

            // Destroy textures created by script
            DestroyScriptTextures();

            // Log
            if (showMessage)
            {
                switch (reason)
                {
                    case AbortReason.API:
                        Logger.LogEx("An API Client has successfully aborted the script {0}.", EntryPoint.FullName);
                        break;
                    case AbortReason.Manual:
                    case AbortReason.Console:
                        Logger.LogEx("Script {0} was successfully aborted by user.", EntryPoint.FullName);
                        break;
                    case AbortReason.Script:
                        Logger.LogEx("Script {0} was successfully aborted by another script (Or by {0} itself).", EntryPoint.FullName);
                        break;
                    case AbortReason.Manager:
                        Logger.LogEx("Manager successfully aborted script {0}.", EntryPoint.FullName);
                        break;
                }
            }

            // Let plugins know
            PluginManager.RaiseOnScriptAbort(ID);

            // Cleanup other script things
            DisposeScript();

            EntryPoint = null;
            return true;
        }
        public void Stop()
        {
            Running = false;
        }

        /// <summary>Starts the script's own thread. Only ScriptHookDotNet scripts have one (for now).</summary>
        public virtual void CreateAndLaunchThread() { }

        public void Wait(int milliseconds)
        {
            if (!IsReady())
                return;

            ThreadManager.WaitInThread(ThreadID, milliseconds);
        }

        /// <summary>
        /// Queues a <see cref="Action"/> to be run on the script's thread.
        /// </summary>
        /// <param name="a">The action to be run on the thread.</param>
        public void QueueOnThreadDispatcher(Action a)
        {
            if (!IsReady())
                return;

            if (ThreadManager.TryGetThread(ThreadID, out Threading.NetThread thread))
            {
                // Dropping is intended (events would pile up while the script waits), but say so for debugging
                if (!thread.GetDispatcher().DispatchAndForget(a))
                    Helper.WriteToDebugOutput(Priority.Default, "Dropped an event for script {0} because its thread is currently waiting.", TheFileInfo.FileName);
            }
            else
            {
                Helper.WriteToDebugOutput(Priority.Medium, "Could not queue action to the thread of script {0}! The thread was not found.", TheFileInfo.FileName);
            }
        }

        protected virtual void CollectPublicFields()
        {
            // Get public fields of entry point
            EntryPointPublicFields = EntryPoint.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public);
        }

        private void DestroyScriptTextures()
        {
            string scriptName = EntryPoint == null ? "UNKNOWN" : EntryPoint.FullName;
            
            if (Textures.Count == 0)
            {
                Logger.LogDebugEx("There are no textures to destroy for script {0}.", scriptName);
                return;
            }

            int texturesCount = Textures.Count;

            // Get rid of each Texture this Script created
            for (int i = 0; i < Textures.Count; i++)
            {
                IntPtr txtPtr = Textures[i];

                if (ImGuiIV.IsTextureValid(txtPtr))
                {
                    if (!ImGuiIV.ReleaseTexture(ref txtPtr))
                        Logger.LogWarningEx("Could not release texture {0} of script {1}.", txtPtr, scriptName);
                }
                else
                {
                    Logger.LogDebugEx("Not destroying texture {0} of script {1} because it's not valid anymore.", txtPtr, scriptName);
                }
            }

            // Clear list
            Textures.Clear();

            // Log
            Logger.LogDebugEx("Destroyed {0} Direct3D9 Textures of script {1}", texturesCount, scriptName);
        }
        #endregion

        #region Functions

        // Script stuff
        public T GetScriptAs<T>()
        {
            return (T)theScriptObject;
        }
        public object GetTheScriptObject()
        {
            return theScriptObject;
        }
        public string GetEntryPointName()
        {
            if (EntryPoint == null)
                return null;

            return EntryPoint.FullName;
        }

        /// <summary>
        /// Gets if this script was already constructed using the <see cref="ConstructScript"/> function.
        /// </summary>
        /// <returns><see langword="true"/> if the script was constructed. Otherwise, <see langword="false"/>.</returns>
        public bool WasConstructed()
        {
            return wasConstructed;
        }

        /// <summary>
        /// Gets if this script can construct instantly the moment it was loaded by <see cref="ScriptManager.LoadAssembly(string)"/>.
        /// <para>ScriptHookDotNet scripts always return <see langword="false"/>: their thread constructs them.</para>
        /// </summary>
        public virtual bool CanScriptConstructInstantly()
        {
            return true;
        }

        /// <summary>
        /// Tries to construct the script aslong as <see cref="CanScriptConstructInstantly"/> allows it.
        /// </summary>
        /// <returns><see langword="true"/> if the script was successfully constructed. <see langword="false"/> when the script could not construct yet, it was already constructed or the construction failed.</returns>
        public bool TryConstructScript()
        {
            if (CanScriptConstructInstantly())
                return ConstructScript();

            return false;
        }

        /// <summary>
        /// Constructs the script object.
        /// </summary>
        /// <returns><see langword="true"/> if the script was successfully constructed. <see langword="false"/> when the script was already constructed or the construction failed.</returns>
        public bool ConstructScript()
        {
            if (WasConstructed())
                return false; // Script was already constructed

            Helper.WriteToDebugOutput(Priority.Default, "About to construct script {0} (Type: {1}, ScriptThreadID: {2}).", TheFileInfo.FileName, ScriptType, ThreadID);

            if (!Construct())
                return false;

            // If this gets here we can safely say the script got constructed
            wasConstructed = true;

            // Set running flag
            Running = true;

            Helper.WriteToDebugOutput(Priority.Default, "Script {0} was constructed!", EntryPoint.FullName);

            return true;
        }

        /// <summary>
        /// Logs a construction failure and lets <see cref="ScriptManager.HandleScriptException"/> handle it.
        /// </summary>
        protected void HandleConstructionException(string kindName, Exception ex)
        {
            Logger.LogError("=======================================================================================");
            Logger.LogErrorEx("An exception occured while trying to construct {0} script '{1}'!", kindName, TheFileInfo.FileName);
            Logger.LogErrorEx("Details: {0}", ex);
            Logger.LogError("=======================================================================================");

            ScriptManager.HandleScriptException(this, string.Empty, ex, true);
        }

        /// <summary>
        /// Gets if the script is ready.
        /// </summary>
        /// <returns><see langword="true"/> if the script is ready. Otherwise, <see langword="false"/>.</returns>
        public virtual bool IsReady()
        {
            return WasConstructed() && Running;
        }

        public virtual bool CanBeAborted(AbortReason reason, bool forceAbort)
        {
            return true;
        }

        // Phone stuff
        public bool AddPhoneNumber(string number, Action a)
        {
            string cleanedNumber = IVSDKDotNet.Helper.CleanPhoneNumber(number);
            
            if (BoundPhoneNumbers.ContainsKey(cleanedNumber))
                return false;

            BoundPhoneNumbers.Add(cleanedNumber, new BoundPhoneNumber(cleanedNumber, a));
            return true;
        }
        public bool RemovePhoneNumber(string number)
        {
            string cleanedNumber = IVSDKDotNet.Helper.CleanPhoneNumber(number);

            if (!BoundPhoneNumbers.ContainsKey(cleanedNumber))
                return false;

            return BoundPhoneNumbers.Remove(cleanedNumber);
        }

        #endregion
    }
}
