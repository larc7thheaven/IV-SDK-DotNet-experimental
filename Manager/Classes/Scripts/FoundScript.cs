using System;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

using Newtonsoft.Json;

using IVSDKDotNet;
using IVSDKDotNet.Native;
using IVSDKDotNet.Attributes;

using Manager.Managers;

namespace Manager.Classes.Scripts
{
    /// <summary>
    /// A script the manager loaded, with the lifecycle both script kinds share (file info, console commands, phone numbers,
    /// textures, abort). <see cref="IVSDKDotNetFoundScript"/> and <see cref="SHDNFoundScript"/> implement what differs.
    /// </summary>
    public abstract class FoundScript
    {

        /// <summary>The owner of all scripts; set once by ScriptManager.Init.</summary>
        internal static IScriptHost Host;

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

        // Lists. Scripts register from their own thread, the console and UI read them on the render thread and an abort
        // clears them from whichever thread aborts, so they are concurrent (Textures: lock it, or use the helpers below).
        public ConcurrentDictionary<string, Action<string[]>> ConsoleCommands;
        public ConcurrentDictionary<string, BoundPhoneNumber> BoundPhoneNumbers;

        // Direct3D9
        public List<IntPtr> Textures;

        // Manager
        public bool PublicFieldsWindowOpen;

        // Thread
        public int ThreadID = -1;

        // Other
        public volatile bool Running;

        // 1 once an abort of this script started; a second (concurrent or later) abort then does nothing
        private int abortStarted;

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
            ConsoleCommands = new ConcurrentDictionary<string, Action<string[]>>();
            BoundPhoneNumbers = new ConcurrentDictionary<string, BoundPhoneNumber>();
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
        /// <param name="sender">The script that sent the command, or null when it is not an active script.</param>
        protected abstract object OnScriptCommandReceived(FoundScript sender, string command, object[] args);
        protected abstract void OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx);
        /// <summary>
        /// Runs once right after a successful <see cref="Construct"/>, when the script already counts as constructed, so a fault
        /// in here aborts it the normal way (uninitialize, dispose, cancel its tasks).
        /// </summary>
        protected virtual void OnConstructed() { }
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
            if (string.IsNullOrEmpty(number))
                return;

            // Numbers are stored cleaned (see AddPhoneNumber), so look the dialed one up the same way
            if (BoundPhoneNumbers.TryGetValue(IVSDKDotNet.Helper.CleanPhoneNumber(number), out BoundPhoneNumber num))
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
        public bool RaiseScriptCommandReceived(FoundScript sender, string command, object[] args, out object result)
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

            string scriptName = GetEntryPointName() ?? TheFileInfo.FileName;

            if (!CanBeAborted(reason, forceAbort))
            {
                Logger.LogDebugEx("Script {0} will not be aborted as it is set to force no abort.", scriptName);
                return false;
            }

            // Several paths can abort the same script (an exception in an event, the console, the API, a reload),
            // also at the same time; only the first one does the work
            if (Interlocked.Exchange(ref abortStarted, 1) != 0)
                return true;

            PublicFieldsWindowOpen = false;

            if (ThreadID != -1)
                ThreadManager.TryShutdownThread(ThreadID);

            TaskManager.CancelTasksOf(ID);

            // Disable the functionality to raise any script events (Except for the Uninitialize event)
            Stop();

            // The script's own code runs below; if it throws, the abort still has to finish (and must not stop the
            // abort of other scripts or reach the game), so each step is guarded
            RunAbortStep(scriptName, "Uninitialize", RaiseUninitialize);
            RunAbortStep(scriptName, "saving its settings", SaveSettingsFile);

            ConsoleCommands.Clear();

            BoundPhoneNumbers.Clear();

            DestroyScriptTextures();

            if (showMessage)
            {
                switch (reason)
                {
                    case AbortReason.API:
                        Logger.LogEx("An API Client has successfully aborted the script {0}.", scriptName);
                        break;
                    case AbortReason.Manual:
                    case AbortReason.Console:
                        Logger.LogEx("Script {0} was successfully aborted by user.", scriptName);
                        break;
                    case AbortReason.Script:
                        Logger.LogEx("Script {0} was successfully aborted by another script (Or by {0} itself).", scriptName);
                        break;
                    case AbortReason.Manager:
                        Logger.LogEx("Manager successfully aborted script {0}.", scriptName);
                        break;
                }
            }

            Guid id = ID;
            RunAbortStep(scriptName, "notifying plugins", () => Host.OnScriptAborted(id));
            RunAbortStep(scriptName, "Dispose", DisposeScript);

            EntryPoint = null;
            return true;
        }
        /// <summary>Gets if an abort of this script started (it may still be running on another thread).</summary>
        public bool WasAbortStarted()
        {
            return Volatile.Read(ref abortStarted) != 0;
        }
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // an AccessViolationException from script code is caught too, instead of ending the game
        private static void RunAbortStep(string scriptName, string step, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Script {0} threw while aborting ({1}); the abort continues. Details: {2}", scriptName, step, ex);
            }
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
            EntryPointPublicFields = EntryPoint.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public);
        }

        private void DestroyScriptTextures()
        {
            string scriptName = EntryPoint == null ? "UNKNOWN" : EntryPoint.FullName;

            IntPtr[] textures;
            lock (Textures)
            {
                textures = Textures.ToArray();
                Textures.Clear();
            }

            if (textures.Length == 0)
            {
                Logger.LogDebugEx("There are no textures to destroy for script {0}.", scriptName);
                return;
            }

            int texturesCount = textures.Length;

            for (int i = 0; i < textures.Length; i++)
            {
                IntPtr txtPtr = textures[i];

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

            Running = true;

            Helper.WriteToDebugOutput(Priority.Default, "Script {0} was constructed!", EntryPoint.FullName);

            OnConstructed();

            // A fault in OnConstructed aborts the script; the caller then has to treat it as not loaded
            return !WasAbortStarted();
        }

        /// <summary>
        /// Logs a construction failure and lets the <see cref="Host"/> handle it.
        /// </summary>
        protected void HandleConstructionException(string kindName, Exception ex)
        {
            Logger.LogError("=======================================================================================");
            Logger.LogErrorEx("An exception occured while trying to construct {0} script '{1}'!", kindName, TheFileInfo.FileName);
            Logger.LogErrorEx("Details: {0}", ex);
            Logger.LogError("=======================================================================================");

            Host.HandleScriptFault(this, string.Empty, ex, true);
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

            return BoundPhoneNumbers.TryAdd(cleanedNumber, new BoundPhoneNumber(cleanedNumber, a));
        }
        public bool RemovePhoneNumber(string number)
        {
            string cleanedNumber = IVSDKDotNet.Helper.CleanPhoneNumber(number);

            return BoundPhoneNumbers.TryRemove(cleanedNumber, out _);
        }

        // Console commands (names are matched lower case, see ConsoleUI)
        public bool AddConsoleCommand(string name, Action<string[]> action)
        {
            if (string.IsNullOrWhiteSpace(name) || action == null)
                return false;

            return ConsoleCommands.TryAdd(name.ToLower(), action);
        }

        // Textures
        /// <returns>False when <paramref name="ptr"/> was already registered.</returns>
        public bool AddTexture(IntPtr ptr)
        {
            lock (Textures)
            {
                if (Textures.Contains(ptr))
                    return false;

                Textures.Add(ptr);
                return true;
            }
        }
        public IntPtr[] GetTexturesSnapshot()
        {
            lock (Textures)
                return Textures.ToArray();
        }

        #endregion
    }
}
