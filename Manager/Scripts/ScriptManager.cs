using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Windows.Forms;

using IVSDKDotNet;

using Manager.Common;
using Manager.Configuration;
using Manager.Plugins;
using Manager.ScriptHookDotNet;

namespace Manager.Scripts
{
    internal static class ScriptManager
    {
        private static bool wasInitialized;

        private static readonly object abortLock = new object();
        private static readonly SnapshotList<FoundScript> activeScripts = new SnapshotList<FoundScript>(onRemoved: x => x.RemovedFromManager = true);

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
            public void HandleScriptFault(FoundScript script, string eventName, Exception ex) => HandleScriptException(script, eventName, ex);
            public void HandleConstructionFault(FoundScript script, Exception ex) => HandleConstructionException(script, ex);
            public FoundScript FindScript(Guid id) => GetFoundScript(id);
            public void ReportScriptIdConflict(string fullName) => ScriptManager.ReportScriptIdConflict(fullName);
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
        /// Aborts every active script of <paramref name="onlyType"/> (null: of any type) that allows it,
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
                    .Where(x => (onlyType == null || x.ScriptType == onlyType) && x.CanBeAborted(forceAbort))
                    .ToArray();

                PluginManager.RaiseOnBeforeScriptsAbort(toAbort.Select(x => x.ID).ToArray());

                // Scripts that refused the abort (ForceNoAbort) stay in the list
                IReadOnlyCollection<FoundScript> aborted = activeScripts.EndAndRemove(toAbort, x => x.Abort(reason, showMessage, forceAbort));
                DetachHooksIfUnused(aborted.Select(x => x.ScriptAssembly));

                PluginManager.RaiseOnAfterScriptsAbort();

                if (onlyType == null)
                    ScriptTextures.ReleaseUnowned();

                if (onlyType == null || onlyType == ScriptType.ScriptHookDotNet)
                    SHDNContentCacheManager.ForceRemoveAll();
            }

            Helper.WriteToDebugOutput(Priority.High, "- - - Finished aborting scripts. - - -");

            Helper.CollectAbortedObjects();
        }
        public static void HandleScriptException(FoundScript target, string eventErrorOccuredIn, Exception ex)
        {
            if (!wasInitialized)
                return;

            Logger.LogErrorEx("Exception caught in '{0}' event of {1} script '{2}'. Error details available below. The script will now abort.", eventErrorOccuredIn, target.ScriptType, target.GetEntryPointName());

            AbortFaultyScript(target, string.Format("[{0}] An error occured in {1} {2}. More details in console.", target.ScriptType, target.GetEntryPointName(), eventErrorOccuredIn), ex);
        }
        private static void HandleConstructionException(FoundScript target, Exception ex)
        {
            if (!wasInitialized)
                return;

            Logger.LogErrorEx("An exception occured while trying to construct {0} script '{1}' ({2})!", target.ScriptType, target.GetEntryPointName(), target.TheFileInfo.FileName);

            AbortFaultyScript(target, string.Format("[{0}] An error occured while constructing script {1}! More details in console.", target.ScriptType, target.GetEntryPointName()), ex);
        }
        private static void AbortFaultyScript(FoundScript target, string notification, Exception ex)
        {
            // No other event reaches the script from here on
            target.Stop();

            // What a constructor throws arrives wrapped, and the wrapper says nothing about the problem
            Exception cause = (ex as TargetInvocationException)?.InnerException ?? ex;
            string possibleSolution = GetPossibleSolution(cause);

            if (possibleSolution != null)
                Logger.LogError(possibleSolution);

            Logger.LogErrorEx("Details: {0}", ex);

            UserNotices.Notify(NotificationType.Error, 8d, notification, cause.Message, string.Concat("ERROR_IN_SCRIPT_", target.GetEntryPointName()), possibleSolution);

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
        private static void ReportScriptIdConflict(string fullName)
        {
            const string possibleSolution = "Possible Solution: Reload the scripts to get rid of the ID conflict. Or let the mod developer know if this issue keeps occuring.";

            Logger.LogErrorEx("Could not load IV-SDK .NET script '{0}' because its ID conflicts with the ID of another loaded script.", fullName);
            Logger.LogError(possibleSolution);

            UserNotices.Notify(NotificationType.Error, 8d,
                string.Format("Could not load script '{0}'!", fullName),
                "The ID of this script conflicts with another ID of an already loaded script.",
                null,
                possibleSolution);
        }

        /// <summary>
        /// Returns the current snapshot of the active scripts (do not modify). Safe to iterate from any thread.
        /// </summary>
        public static FoundScript[] GetActiveScriptsSnapshot()
        {
            return activeScripts.Snapshot;
        }
        public static int GetActiveScriptsCount()
        {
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

            return activeScripts.Snapshot.All(x => !x.ConstructsOnOwnThread || x.WasConstructed());
        }
        /// <returns>False while the manager is not initialized.</returns>
        public static bool TryGetConstructionProgress(out int constructedScripts, out int scriptsToConstruct)
        {
            if (!wasInitialized)
            {
                constructedScripts = 0;
                scriptsToConstruct = 0;
                return false;
            }

            // Both over the same scripts, so the loading screen never shows more constructed scripts than it waits for
            FoundScript[] constructedOnThread = activeScripts.Snapshot.Where(x => x.ConstructsOnOwnThread).ToArray();
            constructedScripts = constructedOnThread.Count(x => x.WasConstructed());
            scriptsToConstruct = constructedOnThread.Length;
            return true;
        }

        public static Script[] GetIVSDKDotNetScripts()
        {
            // Scripts that are not constructed (yet) have no script object
            return activeScripts.Snapshot.Where(x => x.IsIVSDKDotNetScript).Select(x => x.GetScriptAs<Script>()).Where(x => x != null).ToArray();
        }
        public static GTA.Script[] GetScriptHookDotNetScripts()
        {
            return activeScripts.Snapshot.Where(x => x.IsScriptHookDotNetScript).Select(x => x.GetScriptAs<GTA.Script>()).Where(x => x != null).ToArray();
        }

        public static Script GetIVSDKDotNetScript(Guid id)
        {
            return GetIVSDKDotNetScripts().Where(x => x.ID == id).FirstOrDefault();
        }
        public static Script GetIVSDKDotNetScript(string name)
        {
            FoundScript foundScript = GetFoundScript(name);

            // GetFoundScript also finds ScriptHookDotNet scripts, which are no IV-SDK .NET Script
            if (foundScript == null || !foundScript.IsIVSDKDotNetScript)
                return null;

            return foundScript.GetScriptAs<Script>();
        }

        public static string[] GetEntryPointNamesOfActiveScripts()
        {
            return activeScripts.Snapshot.Where(x => x.WasConstructed()).Select(x => x.GetEntryPointName()).ToArray();
        }

        /// <returns>The script, or null when no active script has this ID.</returns>
        public static FoundScript GetFoundScript(Guid id)
        {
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

        /// <returns>The script, or null when no active script has this name.</returns>
        public static FoundScript GetFoundScript(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            return activeScripts.Snapshot.FirstOrDefault(x => MatchesName(x, name));
        }

        /// <summary>Matches a file name or the entry point's full name.</summary>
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
                Logger.LogEx("Aborting script {0}...", script.GetEntryPointName());

            // A script that refuses (ForceNoAbort) keeps running, so it must stay in the list too
            if (!script.Abort(reason, showMessage, forceAbort))
                return false;

            bool wasActive = RemoveFoundScript(script);
            // Without waiting for finalizers, as the passes over all scripts do: a fault aborts a script on the thread it happened on,
            // for which the main thread can be waiting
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
                if (!fs.TryGetConsoleCommand(command, out Action<string[]> action))
                    return;

                wasFound = true;
                RaiseOn(fs, string.Format("ConsoleCommand '{0}'", command), x => action(args));
            });

            return wasFound;
        }

        #region Raisers
        /// <summary>
        /// Raises an event on every active script of the kind <typeparamref name="T"/>. An exception from one script goes to
        /// <see cref="HandleScriptException"/> (which stops that script) and the remaining scripts still get the event.
        /// </summary>
        private static void RaiseOnAll<T>(string eventName, Action<T> raise) where T : FoundScript
        {
            if (!wasInitialized)
                return;

            ForEachActive(x =>
            {
                if (x is T fs)
                    RaiseOn(fs, eventName, raise);
            });
        }
        // HandleProcessCorruptedStateExceptions: on .NET 4 an AccessViolationException (a script passing a stale handle
        // to a native, e.g. LibertyTweaks' ShakeWhenBulletsAreNear in ProcessCamera) skips every ordinary catch and ends
        // the game. With the attribute it reaches HandleScriptException like any other script error: the script stops,
        // the game goes on.
        [HandleProcessCorruptedStateExceptions, SecurityCritical]
        private static void RaiseOn<T>(T fs, string eventName, Action<T> raise) where T : FoundScript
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
        /// <summary>Like <see cref="RaiseOnAll{T}"/>, but on the thread each script gets input on (see <see cref="FoundScript.DeliverInputEvent"/>).</summary>
        private static void RaiseInputEventOnAll<T>(string eventName, Action<T> raise) where T : FoundScript
        {
            ForEachActive(x =>
            {
                if (x is T fs)
                    fs.DeliverInputEvent(() => RaiseOn(fs, eventName, raise));
            });
        }

        /// <summary>For the events only IV-SDK .NET scripts have.</summary>
        private static void RaiseOnIVSDKDotNetScripts(string eventName, Action<Script> raise)
        {
            RaiseOnAll<IVSDKDotNetFoundScript>(eventName, fs =>
            {
                if (fs.IsReady())
                    raise(fs.GetScriptAs<Script>());
            });
        }

        public static void RaiseTick()
        {
            RaiseOnAll<FoundScript>("Tick", fs => fs.RaiseTick());
        }
        public static void RaiseGameLoad()
        {
            RaiseOnIVSDKDotNetScripts("GameLoad", script => script.RaiseGameLoad());
        }
        public static void RaiseGameLoadPriority()
        {
            RaiseOnIVSDKDotNetScripts("GameLoadPriority", script => script.RaiseGameLoadPriority());
        }
        public static void RaiseMountDevice()
        {
            RaiseOnIVSDKDotNetScripts("MountDevice", script => script.RaiseMountDevice());
        }
        public static void RaiseDrawing()
        {
            RaiseOnIVSDKDotNetScripts("Drawing", script => script.RaiseDrawing());
        }
        public static void RaiseProcessCamera()
        {
            RaiseOnIVSDKDotNetScripts("ProcessCamera", script => script.RaiseProcessCamera());
        }
        public static void RaiseProcessAutomobile(UIntPtr vehPtr)
        {
            RaiseOnIVSDKDotNetScripts("ProcessAutomobile", script => script.RaiseProcessAutomobile(vehPtr));
        }
        public static void RaiseProcessPad(UIntPtr padPtr)
        {
            RaiseOnIVSDKDotNetScripts("ProcessPad", script => script.RaiseProcessPad(padPtr));
        }
        public static void RaiseIngameStartup()
        {
            RaiseOnIVSDKDotNetScripts("IngameStartup", script => script.RaiseIngameStartup());
        }

        public static void RaiseOnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            RaiseOnAll<FoundScript>("OnImGuiRendering", fs =>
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
            RaiseInputEventOnAll<FoundScript>("KeyDown", fs => fs.RaiseKeyDown(sender, e));
        }
        public static void RaiseKeyUp(object sender, KeyEventArgs e)
        {
            RaiseInputEventOnAll<FoundScript>("KeyUp", fs => fs.RaiseKeyUp(sender, e));
        }
        public static void RaiseOnConsoleCommand(string command, string[] args)
        {
            // IV-SDK .NET scripts only get the commands they registered, see ExecuteConsoleCommand
            RaiseInputEventOnAll<SHDNFoundScript>("OnConsoleCommand", fs => fs.RaiseOnConsoleCommand(command, args));
        }
        public static void RaiseBoundPhoneNumberAction(string currentNumberInput)
        {
            RaiseOnAll<FoundScript>("BoundPhoneNumberAction", fs => fs.RaiseBoundPhoneNumberAction(currentNumberInput));
        }
        #endregion
    }
}
