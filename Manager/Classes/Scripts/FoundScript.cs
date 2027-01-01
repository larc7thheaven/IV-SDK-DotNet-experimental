using System;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

using IVSDKDotNet;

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
        public readonly ScriptFileInfo TheFileInfo;

        // Assembly stuff
        protected readonly Assembly theAssembly;
        /// <summary>The loaded script file. ScriptHookDotNet scripts of the same file share it; a reload loads a new one.</summary>
        public Assembly ScriptAssembly => theAssembly;
        public readonly Type EntryPoint;
        protected object theScriptObject;
        private bool wasConstructed;

        // Public Fields
        public FieldInfo[] EntryPointPublicFields;
        public List<FieldInfo[]> OtherPublicFields;

        // Lists. Scripts register from their own thread, the console and UI read them on the render thread and an abort
        // clears them from whichever thread aborts, so they are concurrent (Textures: lock it, or use the helpers below).
        public ConcurrentDictionary<string, Action<string[]>> ConsoleCommands;
        public ConcurrentDictionary<string, Action> BoundPhoneNumbers;

        // Direct3D9
        public List<IntPtr> Textures;

        // Thread
        public int ThreadID = -1;

        // Other
        private volatile bool running;
        /// <summary>False once a fault or an abort stopped the script, which is for good.</summary>
        public bool Running => running;
        /// <summary>The user paused the script: it gets no events until it is resumed.</summary>
        public volatile bool IsPaused;

        // 1 once an abort of this script started; a second (concurrent or later) abort then does nothing
        private int abortStarted;
        private readonly object constructionLock = new object(); // for abortStarted and wasConstructed while the constructor runs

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
            ConsoleCommands = new ConcurrentDictionary<string, Action<string[]>>();
            BoundPhoneNumbers = new ConcurrentDictionary<string, Action>();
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

        /// <summary>Runs <paramref name="raise"/>, which raises a key or console event, on the thread the script gets those events on.</summary>
        public virtual void DeliverInputEvent(Action raise) => raise();

        public void RaiseBoundPhoneNumberAction(string number)
        {
            if (string.IsNullOrEmpty(number))
                return;

            // Numbers are stored cleaned (see AddPhoneNumber), so look the dialed one up the same way
            if (BoundPhoneNumbers.TryGetValue(IVSDKDotNet.Helper.CleanPhoneNumber(number), out Action dialedAction))
                dialedAction();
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
            bool isStillConstructing;
            lock (constructionLock)
            {
                isStillConstructing = !wasConstructed;

                // Its constructor can still run on its thread, or wait there. ConstructScript checks this when it is done.
                if (isStillConstructing)
                    abortStarted = 1;
            }

            if (isStillConstructing)
            {
                if (ThreadID != -1)
                    ThreadManager.RequestShutdownOfThread(ThreadID);

                return true;
            }

            string scriptName = GetEntryPointName();

            if (!CanBeAborted(forceAbort))
            {
                Logger.LogWarningEx("Script {0} was not aborted, because it does not allow that (ForceNoAbort).", scriptName);
                return false;
            }

            // Several paths can abort the same script (an exception in an event, the console, the API, a reload),
            // also at the same time; only the first one does the work
            if (Interlocked.Exchange(ref abortStarted, 1) != 0)
                return true;

            // Disable the functionality to raise any script events (Except for the Uninitialize event)
            Stop();

            if (ThreadID != -1)
                ThreadManager.RequestShutdownOfThread(ThreadID);

            TaskManager.CancelTasksOf(ID);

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

            return true;
        }
        /// <summary>Gets if an abort of this script started (it may still be running on another thread).</summary>
        public bool WasAbortStarted()
        {
            return Volatile.Read(ref abortStarted) != 0;
        }
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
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
            running = false;
        }

        /// <summary>Starts the script's own thread. Only ScriptHookDotNet scripts have one (for now).</summary>
        public virtual void CreateAndLaunchThread() { }

        /// <summary>Lets the script's own thread tick, if it has one. The thread also constructs the script, so this works before the script is ready.</summary>
        /// <param name="maximumStartupWait">How many milliseconds to wait for a thread that is still starting.</param>
        public void TickThread(int maximumStartupWait = int.MaxValue)
        {
            if (ThreadManager.TryGetThread(ThreadID, out Threading.NetThread thread))
                thread.TickNow(maximumStartupWait: maximumStartupWait);
        }

        /// <summary>Starts a task that is cancelled when this script is aborted; a fault in it goes through the script error handling.</summary>
        /// <returns>The ID of the task, or <see cref="Guid.Empty"/> if it could not be started.</returns>
        public Guid StartTask(Func<object> funcToExecute, Action<object> continueWithAction)
        {
            return TaskManager.StartTask(ID, funcToExecute, continueWithAction, ex => Host.HandleScriptFault(this, "Task", ex, false));
        }
        /// <summary>Like <see cref="StartTask"/>, but runs <paramref name="actionToExecute"/> again and again.</summary>
        /// <param name="interval">In milliseconds.</param>
        public Guid StartTimer(int interval, Action actionToExecute)
        {
            return TaskManager.StartTimer(ID, interval, actionToExecute, ex => Host.HandleScriptFault(this, "Timer", ex, false));
        }

        public void Wait(int milliseconds)
        {
            // Also while the script is paused: without the wait, its loops would go on without a break
            if (!WasConstructed() || !Running)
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
            IntPtr[] textures;
            lock (Textures)
            {
                textures = Textures.ToArray();
                Textures.Clear();
            }

            ScriptTextures.ReleaseLater(textures, "script " + GetEntryPointName());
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
        /// Gets if this script can construct instantly the moment it was loaded by <see cref="ScriptLoader.LoadAssembly(string)"/>.
        /// <para>ScriptHookDotNet scripts always return <see langword="false"/>: their thread constructs them.</para>
        /// </summary>
        public virtual bool CanScriptConstructInstantly()
        {
            return true;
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

            // Either Abort sees a constructed script and cleans it up, or this sees the abort and does it
            lock (constructionLock)
            {
                if (!WasAbortStarted())
                {
                    running = true;
                    wasConstructed = true;
                }
            }

            if (!wasConstructed) // aborted while the constructor ran
            {
                RunAbortStep(TheFileInfo.FileName, "Dispose", DisposeScript);
                return false;
            }

            Helper.WriteToDebugOutput(Priority.Default, "Script {0} was constructed!", GetEntryPointName());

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

        /// <summary>Gets if the script gets events: it is constructed, not paused, and no fault or abort stopped it.</summary>
        public virtual bool IsReady()
        {
            return WasConstructed() && Running && !IsPaused;
        }

        /// <summary>False when the script set ForceNoAbort and <paramref name="forceAbort"/> does not override it.</summary>
        public virtual bool CanBeAborted(bool forceAbort)
        {
            return true;
        }

        // Phone stuff
        public bool AddPhoneNumber(string number, Action a)
        {
            string cleanedNumber = IVSDKDotNet.Helper.CleanPhoneNumber(number);

            return BoundPhoneNumbers.TryAdd(cleanedNumber, a);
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

            return ConsoleCommands.TryAdd(name.ToLowerInvariant(), action);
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
        public void RemoveTexture(IntPtr ptr)
        {
            lock (Textures)
                Textures.Remove(ptr);
        }
        public IntPtr[] GetTexturesSnapshot()
        {
            lock (Textures)
                return Textures.ToArray();
        }

        #endregion
    }
}
