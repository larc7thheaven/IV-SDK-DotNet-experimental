using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Windows.Forms;

using IVSDKDotNet;

using Manager.Classes;
using Manager.Classes.Scripts;
using Manager.ScriptHookDotNet;
using Manager.UI;

namespace Manager.Managers
{
    internal static class ScriptManager
    {

        #region Variables
        private static bool wasInitialized;

        private static readonly object abortLock = new object();
        private static readonly SnapshotList<FoundScript> activeScripts = new SnapshotList<FoundScript>(onRemoved: x => x.RemovedFromManager = true);

        // Textures registered for a script name that matched no active script; released when all scripts are aborted
        private static readonly List<IntPtr> unownedTextures = new List<IntPtr>();
        #endregion

        #region Methods

        /// <summary>
        /// Creation and loading paths call this, so calling them before <see cref="Init"/> (a boot-order mistake in Main) fails
        /// here instead of showing up later as a null thread or as no scripts being loaded. Query and per-frame methods stay quiet,
        /// because the UI and shutdown legitimately reach them while the manager is not running.
        /// </summary>
        public static void ThrowIfNotInitialized(string caller)
        {
            if (!wasInitialized)
                throw new InvalidOperationException("ScriptManager." + caller + " was called before ScriptManager.Init() or after ScriptManager.Shutdown().");
        }

        /// <summary>Gives the script types what they need from the manager without them referencing it.</summary>
        private sealed class ScriptHost : IScriptHost
        {
            public void HandleScriptFault(FoundScript script, string eventName, Exception ex, bool inConstructor) => HandleScriptException(script, eventName, ex, inConstructor);
            public FoundScript FindScript(Guid id) => GetFoundScript(id);
            public void HandleScriptIdConflict(Script script, string fullName) => ScriptManager.HandleScriptIdConflict(script, fullName);
            public void OnScriptLoaded(Guid id) => PluginManager.RaiseOnScriptLoad(id);
            public void OnScriptAborted(Guid id) => PluginManager.RaiseOnScriptAbort(id);
        }

        public static void Init()
        {
            if (wasInitialized)
                return;

            FoundScript.Host = new ScriptHost();

            activeScripts.Open();

            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;
            activeScripts.Close();
        }

        // Several ScriptHookDotNet scripts can come from one file: its hooks stay until the last of them is gone
        private static void DetachHooksIfUnused(IEnumerable<Assembly> scriptAssemblies)
        {
            foreach (Assembly assembly in scriptAssemblies.Distinct())
            {
                if (!activeScripts.Snapshot.Any(x => x.ScriptAssembly == assembly))
                    MinHookManager.DetachAssembly(assembly);
            }
        }

        /// <summary>
        /// Runs the action for every active script, iterating a snapshot: scripts may be added or removed meanwhile
        /// (also by the action itself) without breaking the loop. Scripts removed during the loop are skipped.
        /// </summary>
        private static void ForEachActive(Action<FoundScript> action)
        {
            foreach (FoundScript fs in activeScripts.Snapshot)
            {
                if (!fs.RemovedFromManager)
                    action(fs);
            }
        }

        public static void CreateAndLaunchAllScriptThreads()
        {
            ThrowIfNotInitialized(nameof(CreateAndLaunchAllScriptThreads));

            ForEachActive(fs => fs.CreateAndLaunchThread());
        }
        /// <summary>Lets the thread of every script that has one tick, also while the scripts are still being constructed.</summary>
        /// <param name="maximumStartupWait">How many milliseconds to wait for each thread that is still starting.</param>
        public static void TickAllScriptThreads(int maximumStartupWait)
        {
            ForEachActive(fs => fs.TickThread(maximumStartupWait));
        }

        /// <summary>
        /// Aborts every active script of <paramref name="onlyType"/> (null: of any type) that allows it for <paramref name="reason"/>,
        /// and removes exactly those from the active list.
        /// </summary>
        /// <param name="forceAbort">Also aborts scripts that set ForceNoAbort.</param>
        public static void AbortScripts(ScriptType? onlyType, AbortReason reason, bool showMessage = false, bool forceAbort = false)
        {
            if (!wasInitialized)
                return;

            if (GetActiveScriptsCount() == 0)
            {
                if (showMessage)
                    Logger.Log("There are no scripts to abort.");

                return;
            }

            Helper.WriteToDebugOutput(Priority.High, "- - - About to abort all scripts of type '{0}'! Reason: {1} - - -", onlyType?.ToString() ?? "All", reason);

            // Serializes whole abort passes, so two callers (console, API, reload) never abort the same scripts at once.
            lock (abortLock)
            {
                FoundScript[] toAbort = activeScripts.Snapshot
                    .Where(x => (onlyType == null || x.ScriptType == onlyType) && x.CanBeAborted(reason, forceAbort))
                    .ToArray();
                HashSet<FoundScript> aborted = new HashSet<FoundScript>();

                PluginManager.RaiseOnBeforeScriptsAbort(toAbort.Select(x => x.ID).ToArray());

                for (int i = 0; i < toAbort.Length; i++)
                {
                    if (toAbort[i].Abort(reason, showMessage, forceAbort))
                        aborted.Add(toAbort[i]);
                }

                // Scripts that refused the abort (ForceNoAbort) stay in the list
                activeScripts.RemoveWhere(aborted.Contains);
                DetachHooksIfUnused(aborted.Select(x => x.ScriptAssembly));

                PluginManager.RaiseOnAfterScriptsAbort();

                // Get rid of registered textures that couldn't be assigned to any script
                if (onlyType == null)
                    DestroyUnownedTextures();

                if (onlyType == null || onlyType == ScriptType.ScriptHookDotNet)
                    SHDNContentCacheManager.ForceRemoveAll();
            }

            Helper.WriteToDebugOutput(Priority.High, "- - - Finished aborting scripts. - - -");

            // Force garbage collection
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        public static void HandleScriptException(FoundScript target, string eventErrorOccuredIn, Exception ex, bool exceptionWithinCtor = false)
        {
            if (!wasInitialized)
                return;

            // Stop script so it doesn't raise any events anymore
            target.Stop();

            // EntryPoint is null once an abort finished (the script may fault again from an event that was already queued)
            string scriptName = target.GetEntryPointName() ?? target.TheFileInfo.FileName;

            string possibleSolution = GetPossibleSolution(ex);

            ScriptType scriptType = target.ScriptType;

            string notificationMsg = string.Format("[{0}] An error occured in {1} {2}. More details in console.", scriptType, scriptName, eventErrorOccuredIn);

            if (exceptionWithinCtor)
                notificationMsg = string.Format("[{0}] An error occured while constructing script {1}! More details in console.", scriptType, scriptName);

            UserNotices.Notify(NotificationType.Error, 8d, notificationMsg, ex.Message, string.Concat("ERROR_IN_SCRIPT_", scriptName), possibleSolution);

            if (!exceptionWithinCtor)
            {
                Logger.LogErrorEx("Exception caught in '{0}' event of {1} script '{2}'. Error details available below. The script will now abort.", eventErrorOccuredIn, scriptType, scriptName);

                if (possibleSolution != null)
                    Logger.LogError(possibleSolution);

                Logger.LogErrorEx("Details: {0}", ex);
            }

            AbortScript(target, AbortReason.Manager, showMessage: true, forceAbort: true);
        }
        /// <returns>What the user or mod developer can do about the exception, or null.</returns>
        private static string GetPossibleSolution(Exception ex)
        {
            switch (ex)
            {
                case MissingMemberException _: // also missing methods and fields
                case TypeLoadException _:
                    return "Possible Solution: Make sure the MOD itself, its DEPENDENCIES and IV-SDK .NET is up-to-date.";
                case FileNotFoundException _:
                case DirectoryNotFoundException _:
                    return "Possible Solution: Make sure the target file/directory is within its desired location, it's not renamed or deleted.";
                case UnauthorizedAccessException _:
                    return "Possible Solution: Make sure GTA has sufficient permissions for the current directory e.g. not within a program files folder, or any other system protected folder.";
                case NotImplementedException _:
                    return "Let the mod developer know that something was marked as not implemented yet.";
                case AccessViolationException _:
                    return "The script called a native or game function that crashed (Access Violation): usually a handle or pointer that is no longer valid, for example right after a save was loaded or the player respawned. Let the mod developer know; the stack trace below names the call.";
                case IVSDKDotNet.Exceptions.NativeNotFoundException _:
                    return "Let the mod developer know, make sure the native was spelled correctly if you are the dev, or open up a new issue on the IV-SDK .NET GitHub repository.";
                default:
                    return null;
            }
        }
        public static void HandleScriptIdConflict(Script script, string fullName)
        {
            const string possibleSolution = "Possible Solution: Reload the scripts to get rid of the ID conflict. Or let the mod developer know if this issue keeps occuring.";

            script.Dispose();

            Logger.LogErrorEx("Could not load IV-SDK .NET script '{0}' because its ID conflicts with the ID of another loaded script.", fullName);
            Logger.LogError(possibleSolution);

            UserNotices.Notify(NotificationType.Error, 8d,
                string.Format("Could not load script '{0}'!", fullName),
                "The ID of this script conflicts with another ID of an already loaded script.",
                null,
                possibleSolution);
        }

        #endregion

        #region Functions

        /// <summary>
        /// Returns the current snapshot of the active scripts (do not modify). Safe to iterate from any thread.
        /// </summary>
        public static FoundScript[] GetActiveScriptsSnapshot()
        {
            if (!wasInitialized)
                return new FoundScript[0];

            return activeScripts.Snapshot;
        }
        public static int GetActiveScriptsCount()
        {
            if (!wasInitialized)
                return 0;

            return activeScripts.Snapshot.Length;
        }

        /// <summary>
        /// Gets if every script that constructs on its own thread (ScriptHookDotNet) was constructed, which is what the loading
        /// screen waits for. Scripts that construct right when loaded are left out: one that is not constructed is waiting for
        /// the user (incompatible mods prompt) and must not hold the loading screen.
        /// </summary>
        public static bool AreAllScriptsConstructed()
        {
            if (!wasInitialized)
                return false;

            return activeScripts.Snapshot.All(x => x.CanScriptConstructInstantly() || x.WasConstructed());
        }
        public static bool GetConstructedScriptsCount(out int constructedScripts, out int scriptsToConstruct)
        {
            if (!wasInitialized)
            {
                constructedScripts = 0;
                scriptsToConstruct = 0;
                return false;
            }

            // Both over the same scripts, so the loading screen never shows more constructed scripts than it waits for
            FoundScript[] constructedOnThread = activeScripts.Snapshot.Where(x => !x.CanScriptConstructInstantly()).ToArray();
            constructedScripts = constructedOnThread.Count(x => x.WasConstructed());
            scriptsToConstruct = constructedOnThread.Length;
            return true;
        }

        public static Script[] GetIVSDKDotNetScripts()
        {
            if (!wasInitialized)
                return Array.Empty<Script>();

            // Scripts that are not constructed (yet) have no script object
            return activeScripts.Snapshot.Where(x => x.IsIVSDKDotNetScript).Select(x => x.GetScriptAs<Script>()).Where(x => x != null).ToArray();
        }
        public static GTA.Script[] GetScriptHookDotNetScripts()
        {
            if (!wasInitialized)
                return Array.Empty<GTA.Script>();

            return activeScripts.Snapshot.Where(x => x.IsScriptHookDotNetScript).Select(x => x.GetScriptAs<GTA.Script>()).Where(x => x != null).ToArray();
        }

        public static Script GetIVSDKDotNetScript(Guid id)
        {
            if (!wasInitialized)
                return null;

            return GetIVSDKDotNetScripts().Where(x => x.ID == id).FirstOrDefault();
        }
        public static Script GetIVSDKDotNetScript(string name)
        {
            if (!wasInitialized)
                return null;

            FoundScript foundScript = GetFoundScript(name);

            // GetFoundScript also finds ScriptHookDotNet scripts, which are no IV-SDK .NET Script
            if (foundScript == null || !foundScript.IsIVSDKDotNetScript)
                return null;

            return foundScript.GetScriptAs<Script>();
        }

        public static string[] GetEntryPointNameOfActiveScripts()
        {
            if (!wasInitialized)
                return Array.Empty<string>();

            return activeScripts.Snapshot.Where(x => x.WasConstructed()).Select(x => x.GetEntryPointName()).ToArray();
        }

        public static FoundScript GetFoundScript(Guid id)
        {
            if (!wasInitialized)
                return null;
            // Every script that is not constructed (yet) reports Guid.Empty as its ID
            if (id == Guid.Empty)
                return null;

            return activeScripts.Snapshot.Where(x => x.ID == id).FirstOrDefault();
        }
        public static bool IsScriptRunning(Guid id)
        {
            FoundScript foundScript = GetFoundScript(id);
            return foundScript != null && foundScript.IsReady();
        }
        public static bool IsScriptRunning(string name)
        {
            FoundScript foundScript = GetFoundScript(name);
            return foundScript != null && foundScript.IsReady();
        }

        /// <summary>Registers a Direct3D9 texture for the script <paramref name="forScript"/>, which releases it when it is aborted.</summary>
        public static void RegisterScriptTexture(string forScript, IntPtr ptr)
        {
            // The wrapper passes the name of the assembly, which stays the same when the file is renamed
            FoundScript fs = activeScripts.Snapshot.LastOrDefault(x => x.ScriptAssembly != null && MinHookManager.GetOwnerName(x.ScriptAssembly) == forScript)
                ?? GetFoundScript(forScript);

            // Direct3D reuses the addresses of released textures: an entry of an earlier texture would release this new one
            lock (unownedTextures)
                unownedTextures.Remove(ptr);
            foreach (FoundScript other in activeScripts.Snapshot)
            {
                if (other != fs)
                    other.RemoveTexture(ptr);
            }

            // A plugin keeps running when the scripts are reloaded, and so do its textures
            if (fs == null && PluginManager.GetActivePluginsSnapshot().Any(x => x.TheAssembly is Assembly plugin && MinHookManager.GetOwnerName(plugin) == forScript))
                return;

            if (fs == null)
            {
                Logger.LogDebug("Could not find script to assign texture to! Adding to global texture list.");
                lock (unownedTextures)
                    unownedTextures.Add(ptr);
                return;
            }

            string scriptName = fs.GetEntryPointName() ?? fs.TheFileInfo.FileName;

            if (!fs.AddTexture(ptr))
            {
                Logger.LogDebugEx("Texture {0} is already registered for script {1}.", ptr, scriptName);
                return;
            }

            Logger.LogDebugEx("Registered texture {0} for script {1}.", ptr, scriptName);
        }
        private static void DestroyUnownedTextures()
        {
            IntPtr[] textures;
            lock (unownedTextures)
            {
                textures = unownedTextures.ToArray();
                unownedTextures.Clear();
            }

            TextureCleanup.ReleaseLater(textures, "no particular script");
        }

        public static FoundScript GetFoundScript(string name)
        {
            if (!wasInitialized)
                return null;
            if (string.IsNullOrWhiteSpace(name))
                return null;

            return activeScripts.Snapshot.FirstOrDefault(x => MatchesName(x, name));
        }

        /// <summary>
        /// Matches a file name or the entry point's full name. A script that is being aborted is still in the snapshot
        /// while its EntryPoint is already null, so that is checked too.
        /// </summary>
        private static bool MatchesName(FoundScript fs, string name)
        {
            return fs.TheFileInfo.DoesStringMatchWithAnyFileName(name, ignoreCase: true)
                || string.Equals(fs.GetEntryPointName(), name, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Finds the ScriptHookDotNet script a new <see cref="GTA.Script"/> instance of type <paramref name="typeFullName"/> belongs to:
        /// the one with exactly that entry point that has no instance yet, else the usual name lookup.
        /// </summary>
        public static FoundScript GetSHDNScriptForLateInitialization(string typeFullName)
        {
            if (!wasInitialized || string.IsNullOrWhiteSpace(typeFullName))
                return null;

            FoundScript[] scripts = activeScripts.Snapshot;
            return scripts.FirstOrDefault(x => x.IsScriptHookDotNetScript && x.GetTheScriptObject() == null
                    && string.Equals(x.GetEntryPointName(), typeFullName, StringComparison.Ordinal))
                ?? scripts.FirstOrDefault(x => x.IsScriptHookDotNetScript
                    && string.Equals(x.GetEntryPointName(), typeFullName, StringComparison.Ordinal))
                ?? GetFoundScript(typeFullName);
        }

        public static bool AddFoundScript(FoundScript script)
        {
            return activeScripts.Add(script);
        }
        public static bool RemoveFoundScript(FoundScript script)
        {
            if (!activeScripts.Remove(script))
                return false;

            DetachHooksIfUnused(new[] { script.ScriptAssembly });
            return true;
        }

        public static bool AbortScript(FoundScript script, AbortReason reason, bool showMessage, bool forceAbort = false)
        {
            if (!wasInitialized)
                return false;

            if (script == null)
                return false;

            if (showMessage)
                Logger.LogEx("Aborting script {0}...", script.GetEntryPointName() ?? script.TheFileInfo.FileName);

            // A script that refuses (ForceNoAbort) keeps running, so it must stay in the list too
            if (!script.Abort(reason, showMessage, forceAbort))
                return false;

            bool wasActive = RemoveFoundScript(script);
            GC.Collect();
            return wasActive;
        }
        public static bool AbortScript(Guid id, AbortReason reason, bool showMessage, bool forceAbort = false)
        {
            return AbortScript(GetFoundScript(id), reason, showMessage, forceAbort);
        }

        public static bool SendScriptCommand(Guid sender, Guid toScript, string command, object[] parameters, out object result)
        {
            return SendScriptCommand(sender, GetFoundScript(toScript), command, parameters, out result);
        }
        public static bool SendScriptCommand(Guid sender, string toScript, string command, object[] parameters, out object result)
        {
            return SendScriptCommand(sender, GetFoundScript(toScript), command, parameters, out result);
        }

        /// <summary>Raises ScriptCommandReceived on <paramref name="foundScript"/>; false when it is null, refused the command or threw.</summary>
        public static bool SendScriptCommand(Guid sender, FoundScript foundScript, string command, object[] parameters, out object result)
        {
            bool wasHandled = false;
            object commandResult = null;

            if (foundScript != null)
                RaiseOn(foundScript, "ScriptCommandReceived", fs => wasHandled = fs.RaiseScriptCommandReceived(GetFoundScript(sender), command, parameters, out commandResult));

            result = commandResult;
            return wasHandled;
        }

        /// <summary>Runs the console command <paramref name="command"/> (lower case) of every script that registered it.</summary>
        /// <returns>False when no script has this command.</returns>
        public static bool ExecuteConsoleCommand(string command, string[] args)
        {
            bool wasFound = false;

            ForEachActive(fs =>
            {
                if (!fs.ConsoleCommands.TryGetValue(command, out Action<string[]> action))
                    return;

                wasFound = true;
                RaiseOn(fs, string.Format("ConsoleCommand '{0}'", command), x => action(args));
            });

            return wasFound;
        }

        #endregion

        #region Raisers
        /// <summary>
        /// Raises an event on every active script. An exception from one script goes to <see cref="HandleScriptException"/>
        /// (which stops that script) and the remaining scripts still get the event.
        /// </summary>
        private static void RaiseOnAll(string eventName, Action<FoundScript> raise)
        {
            if (!wasInitialized)
                return;

            ForEachActive(fs => RaiseOn(fs, eventName, raise));
        }
        // HandleProcessCorruptedStateExceptions: on .NET 4 an AccessViolationException (a script passing a stale handle
        // to a native, e.g. LibertyTweaks' ShakeWhenBulletsAreNear in ProcessCamera) skips every ordinary catch and ends
        // the game. With the attribute it reaches HandleScriptException like any other script error: the script stops,
        // the game goes on.
        [HandleProcessCorruptedStateExceptions, SecurityCritical]
        private static void RaiseOn(FoundScript fs, string eventName, Action<FoundScript> raise)
        {
            try
            {
                raise(fs);
            }
            catch (Exception ex)
            {
                HandleScriptException(fs, eventName, ex);
            }
        }
        /// <summary>
        /// Like <see cref="RaiseOnAll"/>, but ScriptHookDotNet scripts get the event queued on their own script thread,
        /// while IV-SDK .NET scripts (when included) get it right away.
        /// </summary>
        private static void RaiseInputEventOnAll(string eventName, Action<FoundScript> raise, bool includeIVSDKDotNetScripts)
        {
            if (!wasInitialized)
                return;

            ForEachActive(fs =>
            {
                if (fs.IsScriptHookDotNetScript)
                    fs.QueueOnThreadDispatcher(() => RaiseOn(fs, eventName, raise));
                else if (includeIVSDKDotNetScripts)
                    RaiseOn(fs, eventName, raise);
            });
        }

        public static void RaiseTick()
        {
            RaiseOnAll("Tick", fs => fs.RaiseTick());
        }
        public static void RaiseGameLoad()
        {
            RaiseOnAll("GameLoad", fs => fs.RaiseGameLoad());
        }
        public static void RaiseGameLoadPriority()
        {
            RaiseOnAll("GameLoadPriority", fs => fs.RaiseGameLoadPriority());
        }
        public static void RaiseMountDevice()
        {
            RaiseOnAll("MountDevice", fs => fs.RaiseMountDevice());
        }
        public static void RaiseDrawing()
        {
            RaiseOnAll("Drawing", fs => fs.RaiseDrawing());
        }
        public static void RaiseProcessCamera()
        {
            RaiseOnAll("ProcessCamera", fs => fs.RaiseProcessCamera());
        }
        public static void RaiseProcessAutomobile(UIntPtr vehPtr)
        {
            RaiseOnAll("ProcessAutomobile", fs => fs.RaiseProcessAutomobile(vehPtr));
        }
        public static void RaiseProcessPad(UIntPtr padPtr)
        {
            RaiseOnAll("ProcessPad", fs => fs.RaiseProcessPad(padPtr));
        }
        public static void RaiseIngameStartup()
        {
            RaiseOnAll("IngameStartup", fs => fs.RaiseIngameStartup());
        }

        public static void RaiseOnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            RaiseOnAll("OnImGuiRendering", fs =>
            {
                try
                {
                    fs.RaiseOnImGuiRendering(devicePtr, ctx);
                }
                finally
                {
                    // The script itself might've changed the style of ImGui so we need to reset it for the next script
                    ImGuiStyleReset.Apply();
                }
            });
        }

        public static void RaiseKeyDown(object sender, KeyEventArgs e)
        {
            RaiseInputEventOnAll("KeyDown", fs => fs.RaiseKeyDown(sender, e), includeIVSDKDotNetScripts: true);
        }
        public static void RaiseKeyUp(object sender, KeyEventArgs e)
        {
            RaiseInputEventOnAll("KeyUp", fs => fs.RaiseKeyUp(sender, e), includeIVSDKDotNetScripts: true);
        }
        public static void RaiseOnConsoleCommand(string command, string[] args)
        {
            // IV-SDK .NET scripts only get the commands they registered, see ExecuteConsoleCommand
            RaiseInputEventOnAll("OnConsoleCommand", fs => fs.RaiseOnConsoleCommand(command, args), includeIVSDKDotNetScripts: false);
        }
        public static void RaiseBoundPhoneNumberAction(string currentNumberInput)
        {
            RaiseOnAll("BoundPhoneNumberAction", fs => fs.RaiseBoundPhoneNumberAction(currentNumberInput));
        }
        #endregion

    }
}
