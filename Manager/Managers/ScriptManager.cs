using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Text;
using System.Windows.Forms;

using IVSDKDotNet;

using Manager.Classes;
using Manager.Classes.Scripts;
using Manager.UI;
using Manager.Classes.Tasks;

namespace Manager.Managers
{
    internal static class ScriptManager
    {

        #region Variables
        private static bool wasInitialized;

        private static readonly object abortLock = new object();
        private static List<FoundScript> activeScripts;

        // Copy-on-write snapshot of activeScripts. Every add/remove/clear happens under listLock and rebuilds this array,
        // so events, queries and the UI can iterate it from any thread while scripts are added or removed (for example
        // when a script throws inside an event and gets aborted, or a constructor fails on a script thread).
        // listLock is only held for the list operation itself, never while calling out.
        private static readonly object listLock = new object();
        private static volatile FoundScript[] activeScriptsSnapshot = new FoundScript[0];

        public static DateTime LastScriptLoadTime;

        // Textures registered for a script name that matched no active script; released when all scripts are aborted
        private static readonly List<IntPtr> unownedTextures = new List<IntPtr>();
        #endregion

        #region Methods

        /// <summary>
        /// Creation and loading paths call this, so calling them before <see cref="Init"/> (a boot-order mistake in Main) fails
        /// here instead of showing up later as a null thread or as no scripts being loaded. Query and per-frame methods stay quiet,
        /// because the UI and shutdown legitimately reach them while the manager is not running.
        /// </summary>
        private static void ThrowIfNotInitialized(string caller)
        {
            if (!wasInitialized)
                throw new InvalidOperationException("ScriptManager." + caller + " was called before ScriptManager.Init() or after ScriptManager.Shutdown().");
        }

        /// <summary>Gives the script types what they need from the manager without them referencing it.</summary>
        private sealed class ScriptHost : IScriptHost
        {
            public void HandleScriptFault(FoundScript script, string eventName, Exception ex, bool inConstructor) => HandleScriptException(script, eventName, ex, inConstructor);
            public FoundScript FindScript(Guid id) => GetFoundScript(id);
            public void HandleScriptIdConflict(ScriptType scriptType, object script, string fullName) => ScriptManager.HandleScriptIdConflict(scriptType, script, fullName);
            public void OnScriptLoaded(Guid id) => PluginManager.RaiseOnScriptLoad(id);
            public void OnScriptAborted(Guid id) => PluginManager.RaiseOnScriptAbort(id);
        }

        public static void Init()
        {
            if (wasInitialized)
                return;

            FoundScript.Host = new ScriptHost();

            lock (listLock)
            {
                activeScripts = new List<FoundScript>();
                activeScriptsSnapshot = new FoundScript[0];
            }

            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;

            lock (listLock)
            {
                if (activeScripts != null)
                {
                    MarkRemoved(activeScripts);
                    activeScripts.Clear();
                    activeScripts = null;
                }
                activeScriptsSnapshot = new FoundScript[0];
            }
        }

        // Must be called with listLock held
        private static void RebuildSnapshot()
        {
            activeScriptsSnapshot = activeScripts.ToArray();
        }
        private static void MarkRemoved(IEnumerable<FoundScript> scripts)
        {
            foreach (FoundScript fs in scripts)
                fs.RemovedFromManager = true;
        }
        private static int RemoveActiveScriptsWhere(Predicate<FoundScript> match)
        {
            lock (listLock)
            {
                if (activeScripts == null) // Shutdown ran meanwhile
                    return 0;

                int removed = activeScripts.RemoveAll(x =>
                {
                    if (!match(x))
                        return false;

                    x.RemovedFromManager = true;
                    return true;
                });
                RebuildSnapshot();
                return removed;
            }
        }

        /// <summary>
        /// Detaches a script file whose scripts are all gone from the game: its MinHook hooks and its handlers of the static hook
        /// events. Those are not tied to the script object, so an aborted script kept answering them (for example claimed that a
        /// network game is running), and after a reload the old and the new instance both did.
        /// </summary>
        private static void DetachHooksIfUnused(IEnumerable<Assembly> scriptAssemblies)
        {
            foreach (Assembly assembly in scriptAssemblies.Distinct())
            {
                if (assembly == null || activeScriptsSnapshot.Any(x => x.ScriptAssembly == assembly))
                    continue;

                try
                {
                    MinHookManager.ReleaseHooksOf(assembly);

                    int removed = Reflection.LocalHooking.RemoveAllHandlersOf(assembly);
                    if (removed > 0)
                        Logger.LogDebugEx("Removed {0} hook handler(s) that {1} left behind.", removed, assembly.GetName().Name);
                }
                catch (Exception ex)
                {
                    Logger.LogErrorEx("Could not detach the hooks of {0}. Details: {1}", assembly.GetName().Name, ex);
                }
            }
        }

        /// <summary>
        /// Runs the action for every active script, iterating a snapshot: scripts may be added or removed meanwhile
        /// (also by the action itself) without breaking the loop. Scripts removed during the loop are skipped.
        /// </summary>
        private static void ForEachActive(Action<FoundScript> action)
        {
            FoundScript[] arr = activeScriptsSnapshot;
            for (int i = 0; i < arr.Length; i++)
            {
                FoundScript fs = arr[i];
                if (fs.RemovedFromManager)
                    continue;

                action(fs);
            }
        }

        public static void LoadAllScripts()
        {
            ThrowIfNotInitialized(nameof(LoadAllScripts));

            Helper.WriteToDebugOutput(Priority.Default, "- - - About to load both IV-SDK .NET and ScriptHookDotNet scripts... - - -");

            LoadIVSDKDotNetScripts();
            LoadSHDNScripts();
        }
        public static void LoadIVSDKDotNetScripts()
        {
            ThrowIfNotInitialized(nameof(LoadIVSDKDotNetScripts));

            Helper.WriteToDebugOutput(Priority.Default, "- About to load IV-SDK .NET scripts... -");

            // Abort currently loaded IV-SDK .NET scripts
            AbortScripts(ScriptType.IVSDKDotNet, AbortReason.Manager);

            // Load IV-SDK .NET scripts
            string[] scriptFiles = FileCacheManager.GetCachedFiles(Folder.IVSDKDotNet_Scripts).OrderBy(x => Path.GetFileName(x)).ToArray();

            int count = 0;

            for (int i = 0; i < scriptFiles.Length; i++)
            {
                if (LoadAssembly(scriptFiles[i]))
                    count++;
            }

            // Log
            Helper.WriteToDebugOutput(Priority.Default, "- Finished loading IV-SDK .NET scripts! -");
            Logger.LogEx("Finished loading {0} IV-SDK .NET script(s).", count);

            LastScriptLoadTime = DateTime.Now;
        }
        public static void LoadSHDNScripts()
        {
            ThrowIfNotInitialized(nameof(LoadSHDNScripts));

            if (CLR.CLRBridge.DisableScriptHookDotNetLoading)
            {
                UserNotices.Notify(NotificationType.Warning, 7d, "Could not load ScriptHookDotNet mods", "The IV-SDK .NET ScriptHookDotNet mod loader got disabled because the old ScriptHookDotNet is currently installed.", "SHDN_MOD_LOADING_IS_DISABLED");
                return;
            }
            if (!Config.LoadScriptHookDotNetScripts)
                return;
            if (!SHDNManager.ScriptHookDotNetHasExpectedMembers)
                return; // another ScriptHookDotNet is in use (logged by SHDNManager); it runs these scripts itself

            Helper.WriteToDebugOutput(Priority.Default, "- About to load ScriptHookDotNet scripts... -");

            // Abort currently loaded ScriptHookDotNet scripts
            AbortScripts(ScriptType.ScriptHookDotNet, AbortReason.Manager);

            // Load ScriptHookDotNet scripts
            string[] scriptFiles = FileCacheManager.GetCachedFiles(Folder.Scripts).OrderBy(x => Path.GetFileName(x)).ToArray();

            int count = 0;

            for (int i = 0; i < scriptFiles.Length; i++)
            {
                if (LoadAssembly(scriptFiles[i]))
                    count++;
            }

            // Log
            Helper.WriteToDebugOutput(Priority.Default, "- Finished loading ScriptHookDotNet scripts! -");
            Logger.LogEx("Finished loading {0} ScriptHookDotNet script(s).", count);

            LastScriptLoadTime = DateTime.Now;
        }

        /// <summary>
        /// Loads the script file <paramref name="name"/> from the cached script folders. Names are only matched against
        /// files already in those folders, so a path in <paramref name="name"/> cannot load anything from elsewhere.
        /// </summary>
        public static LoadScriptResult LoadScript(string name)
        {
            ThrowIfNotInitialized(nameof(LoadScript));

            if (GetFoundScript(name) != null)
            {
                Logger.LogWarningEx("Script {0} is already loaded.", name);
                return LoadScriptResult.AlreadyLoaded;
            }

            string scriptPath = FileCacheManager.GetFullPathOfCachedFile(name, Folder.Scripts | Folder.IVSDKDotNet_Scripts);
            if (string.IsNullOrEmpty(scriptPath))
            {
                Logger.LogWarningEx("Could not find script file {0}!", name);
                return LoadScriptResult.NotFound;
            }

            if (!LoadAssembly(scriptPath))
                return LoadScriptResult.Failed;

            Logger.LogEx("Script {0} got loaded!", name);
            return LoadScriptResult.Loaded;
        }

        public static void CreateAndLaunchAllScriptThreads()
        {
            ThrowIfNotInitialized(nameof(CreateAndLaunchAllScriptThreads));

            ForEachActive(fs =>
            {
                fs.CreateAndLaunchThread();
            });
        }

        /// <summary>
        /// Aborts every active script of <paramref name="onlyType"/> (null: of any type) that allows it for <paramref name="reason"/>,
        /// and removes exactly those from the active list.
        /// </summary>
        public static void AbortScripts(ScriptType? onlyType, AbortReason reason, bool showMessage = false)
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
            // The list itself is guarded by listLock inside RemoveActiveScriptsWhere.
            lock (abortLock)
            {
                FoundScript[] toAbort = activeScriptsSnapshot
                    .Where(x => (onlyType == null || x.ScriptType == onlyType) && x.CanBeAborted(reason, false))
                    .ToArray();
                HashSet<FoundScript> aborted = new HashSet<FoundScript>();

                PluginManager.RaiseOnBeforeScriptsAbort(toAbort.Select(x => x.ID).ToArray());

                for (int i = 0; i < toAbort.Length; i++)
                {
                    if (toAbort[i].Abort(reason, showMessage))
                        aborted.Add(toAbort[i]);
                }

                // Scripts that refused the abort (ForceNoAbort) stay in the list
                RemoveActiveScriptsWhere(aborted.Contains);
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
        public static void HandleScriptException(FoundScript target, string eventErrorOccuredIn, Exception ex, bool exceptionWithinCtor = false, double notifySecondsVisible = 8.0d)
        {
            if (!wasInitialized)
                return;

            // Stop script so it doesn't raise any events anymore
            target.Stop();

            // EntryPoint is null once an abort finished (the script may fault again from an event that was already queued)
            string scriptName = target.GetEntryPointName() ?? target.TheFileInfo.FileName;

            // Figure out what kind of exception we got, so we can add a possible solution text to the notification
            string possibleSolution = null;

            if (ex is MissingFieldException || ex is MissingMemberException || ex is MissingMethodException || ex is TypeLoadException)
            {
                possibleSolution = "Possible Solution: Make sure the MOD itself, its DEPENDENCIES and IV-SDK .NET is up-to-date.";
            }
            else if (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                possibleSolution = "Possible Solution: Make sure the target file/directory is within its desired location, it's not renamed or deleted.";
            }
            else if (ex is UnauthorizedAccessException)
            {
                possibleSolution = "Possible Solution: Make sure GTA has sufficient permissions for the current directory e.g. not within a program files folder, or any other system protected folder.";
            }
            else if (ex is NotImplementedException)
            {
                possibleSolution = "Let the mod developer know that something was marked as not implemented yet.";
            }
            else if (ex is AccessViolationException)
            {
                possibleSolution = "The script called a native or game function that crashed (Access Violation): usually a handle or pointer that is no longer valid, for example right after a save was loaded or the player respawned. Let the mod developer know; the stack trace below names the call.";
            }
            else if (ex is IVSDKDotNet.Exceptions.NativeNotFoundException)
            {
                possibleSolution = "Let the mod developer know, make sure the native was spelled correctly if you are the dev, or open up a new issue on the IV-SDK .NET GitHub repository.";
            }

            // Show and Log the error
            ScriptType scriptType = target.ScriptType;

            string notificationMsg = string.Format("[{0}] An error occured in {1} {2}. More details in console.", scriptType, scriptName, eventErrorOccuredIn);

            if (exceptionWithinCtor)
                notificationMsg = string.Format("[{0}] An error occured while constructing script {1}! More details in console.", scriptType, scriptName);

            UserNotices.Notify(NotificationType.Error, notifySecondsVisible, notificationMsg, ex.Message, string.Concat("ERROR_IN_SCRIPT_", scriptName), possibleSolution);

            if (!exceptionWithinCtor)
            {
                Logger.LogErrorEx("Exception caught in '{0}' event of {1} script '{2}'. Error details available below. The script will now abort.", eventErrorOccuredIn, scriptType, scriptName);

                if (possibleSolution != null)
                    Logger.LogError(possibleSolution);

                Logger.LogErrorEx("Details: {0}", ex);
            }

            // Abort script
            AbortScript(AbortReason.Manager, target, true, true);
        }
        public static void HandleScriptIdConflict(ScriptType scriptType, object script, string fullName)
        {
            if (!wasInitialized)
                return;
            if (script == null)
                return;

            // Dispose script
            switch (scriptType)
            {
                case ScriptType.IVSDKDotNet:

                    ((Script)script).Dispose();

                    // Log to console
                    Logger.LogErrorEx("Could not load IV-SDK .NET script '{0}' because its ID conflicts with the ID of another loaded script.", fullName);

                    break;
                case ScriptType.ScriptHookDotNet:

                    ((GTA.Script)script).Dispose();

                    // Log to console
                    Logger.LogErrorEx("Could not load ScriptHookDotNet script '{0}' because its ID conflicts with the ID of another loaded script.", fullName);

                    break;
            }

            Logger.LogError("Possible Solution: Reload the scripts to get rid of the ID conflict. Or let the mod developer know if this issue keeps occuring.");

            UserNotices.Notify(NotificationType.Error, 8d,
                string.Format("Could not load IV-SDK .NET script '{0}'!", fullName),
                "The ID of this script conflicts with another ID of an already loaded script.",
                null,
                "Possible Solution: Reload the scripts to get rid of the ID conflict. Or let the mod developer know if this issue keeps occuring.");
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

            return activeScriptsSnapshot;
        }
        public static int GetActiveScriptsCount()
        {
            if (!wasInitialized)
                return 0;

            return activeScriptsSnapshot.Length;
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

            return activeScriptsSnapshot.All(x => x.CanScriptConstructInstantly() || x.WasConstructed());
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
            FoundScript[] constructedOnThread = activeScriptsSnapshot.Where(x => !x.CanScriptConstructInstantly()).ToArray();
            constructedScripts = constructedOnThread.Count(x => x.WasConstructed());
            scriptsToConstruct = constructedOnThread.Length;
            return true;
        }

        public static Script[] GetIVSDKDotNetScripts()
        {
            if (!wasInitialized)
                return Array.Empty<Script>();

            // Scripts that are not constructed (yet) have no script object
            return activeScriptsSnapshot.Where(x => x.IsIVSDKDotNetScript).Select(x => x.GetScriptAs<Script>()).Where(x => x != null).ToArray();
        }
        public static GTA.Script[] GetScriptHookDotNetScripts()
        {
            if (!wasInitialized)
                return Array.Empty<GTA.Script>();

            return activeScriptsSnapshot.Where(x => x.IsScriptHookDotNetScript).Select(x => x.GetScriptAs<GTA.Script>()).Where(x => x != null).ToArray();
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

            return activeScriptsSnapshot.Where(x => x.WasConstructed()).Select(x => x.GetEntryPointName()).ToArray();
        }

        public static FoundScript GetFoundScript(Guid id)
        {
            if (!wasInitialized)
                return null;
            // Every script that is not constructed (yet) reports Guid.Empty as its ID
            if (id == Guid.Empty)
                return null;

            return activeScriptsSnapshot.Where(x => x.ID == id).FirstOrDefault();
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
            FoundScript fs = GetFoundScript(forScript);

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

            if (textures.Length == 0)
                return;

            Logger.LogDebugEx("Trying to get rid of {0} textures registered in the global textures list.", textures.Length);

            for (int i = 0; i < textures.Length; i++)
            {
                IntPtr texturePtr = textures[i];

                if (!ImGuiIV.IsTextureValid(texturePtr))
                    Logger.LogDebugEx("Not destroying texture {0} registered in the global textures list because it's not valid anymore.", texturePtr);
                else if (!ImGuiIV.ReleaseTexture(ref texturePtr))
                    Logger.LogWarningEx("Could not release texture {0} registered in the global textures list.", texturePtr);
            }
        }

        public static FoundScript GetFoundScript(string name)
        {
            if (!wasInitialized)
                return null;
            if (string.IsNullOrWhiteSpace(name))
                return null;

            return activeScriptsSnapshot.FirstOrDefault(x => MatchesName(x, name));
        }

        /// <summary>
        /// Matches a file name or the entry point's full name. A script that is being aborted is still in the snapshot
        /// while its EntryPoint is already null, so that is checked too.
        /// </summary>
        private static bool MatchesName(FoundScript fs, string name)
        {
            return fs.TheFileInfo.DoesStringMatchWithAnyFileName(name, true)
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

            FoundScript[] scripts = activeScriptsSnapshot;
            return scripts.FirstOrDefault(x => x.IsScriptHookDotNetScript && x.GetTheScriptObject() == null
                    && string.Equals(x.GetEntryPointName(), typeFullName, StringComparison.Ordinal))
                ?? scripts.FirstOrDefault(x => x.IsScriptHookDotNetScript
                    && string.Equals(x.GetEntryPointName(), typeFullName, StringComparison.Ordinal))
                ?? GetFoundScript(typeFullName);
        }

        /// <param name="name">Name of a script's assembly, without the '.ivsdk' suffix. Not the file name: a renamed file keeps its assembly name.</param>
        public static FoundScript GetActiveScriptByAssemblyName(string name)
        {
            if (!wasInitialized || string.IsNullOrEmpty(name))
                return null;

            return activeScriptsSnapshot.LastOrDefault(x => x.ScriptAssembly != null
                && string.Equals(x.ScriptAssembly.GetName().Name.Replace(".ivsdk", ""), name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool DoesFoundScriptExists(Guid id)
        {
            if (!wasInitialized)
                return false;
            if (id == Guid.Empty)
                return false;

            return activeScriptsSnapshot.Any(x => x.ID == id);
        }
        public static bool DoesFoundScriptExists(string name)
        {
            if (!wasInitialized)
                return false;

            if (string.IsNullOrEmpty(name))
                return false;

            return activeScriptsSnapshot.Any(x => MatchesName(x, name));
        }

        public static bool AddFoundScript(FoundScript script)
        {
            if (!wasInitialized)
                return false;
            lock (listLock)
            {
                if (activeScripts == null || activeScripts.Contains(script)) // null: Shutdown ran meanwhile
                    return false;

                script.RemovedFromManager = false;
                activeScripts.Add(script);
                RebuildSnapshot();
            }
            return true;
        }
        public static bool RemoveFoundScript(FoundScript script)
        {
            if (!wasInitialized)
                return false;

            lock (listLock)
            {
                if (activeScripts == null) // Shutdown ran meanwhile
                    return false;

                if (!activeScripts.Remove(script))
                    return false;

                script.RemovedFromManager = true;
                RebuildSnapshot();
            }

            DetachHooksIfUnused(new[] { script.ScriptAssembly });
            return true;
        }

        public static bool AbortScript(AbortReason reason, FoundScript script, bool showMessage, bool forceAbort = false)
        {
            if (!wasInitialized)
                return false;

            if (script != null)
            {
                if (showMessage)
                    Logger.LogEx("Aborting script {0}...", script.GetEntryPointName() ?? script.TheFileInfo.FileName);

                // A script that refuses (ForceNoAbort) keeps running, so it must stay in the list too
                if (!script.Abort(reason, showMessage, forceAbort))
                    return false;

                bool result = RemoveFoundScript(script);
                GC.Collect();
                return result;
            }

            return false;
        }
        public static bool AbortScript(AbortReason reason, Guid id, bool showMessage, bool forceAbort = false)
        {
            if (!wasInitialized)
                return false;

            return AbortScript(reason, GetFoundScript(id), showMessage, forceAbort);
        }

        private static bool HandleScriptHookDotNetAssemblyLoading(ScriptFileInfo scriptFileInfo, Assembly assembly)
        {
            Type[] entryPointTypes = assembly.GetTypes().Where(x => x.IsSubclassOf(typeof(GTA.Script))).ToArray();

            if (entryPointTypes.Length == 0)
            {
                Logger.LogWarningEx("Could not load ScriptHookDotNet script '{0}' because no entry-point could be found.", scriptFileInfo.FileName);
                return false;
            }

            for (int i = 0; i < entryPointTypes.Length; i++)
            {
                Type entryPointType = entryPointTypes[i];

                // Log
                Logger.LogEx("Found ScriptHookDotNet script '{0}' within file '{1}'. It will construct at a later point.", entryPointType.FullName, scriptFileInfo.FileName);

                // Create new FoundScript object for each script inside the given assembly
                // The FoundScript object does not actually get initialized fully.
                // When the constructor of the GTA.Script gets called, it will handle the initialization of the FoundScript object (SHDN_LateInitializeScript function will get called).
                FoundScript foundScript = new SHDNFoundScript(scriptFileInfo, assembly, entryPointType);

                // We need to put it in the list early for ScriptHookDotNet so the SHDN_LateInitializeScript function can find the script in the ActiveScripts list.
                AddFoundScript(foundScript);
            }

            return true;
        }
        public static bool LoadAssembly(string path)
        {
            if (!wasInitialized)
                return false;
            if (string.IsNullOrWhiteSpace(path))
                return false;

            ScriptFileInfo scriptFileInfo = new ScriptFileInfo(path);

            if (!scriptFileInfo.Parse())
                return false;

            // Check if script is already loaded
            FoundScript foundScript = GetFoundScript(scriptFileInfo.FileNameWithoutExtension);

            if (foundScript != null)
            {
                Logger.LogWarningEx("Not loading script '{0}' because it is already loaded.", scriptFileInfo.FileName);
                return false;
            }

            // Try loading the assembly and get the script entry-point type from the loaded assembly
            try
            {
                using (FileStream fs = scriptFileInfo.OpenStream())
                {
                    // Load the assembly into the domain
                    Assembly assembly = Assembly.Load(Helper.GetByteArray(fs));

                    // If script is a ScriptHookDotNet script then handle it differently
                    if (scriptFileInfo.IsScriptHookDotNetScript)
                    {
                        if (CLR.CLRBridge.DisableScriptHookDotNetLoading)
                        {
                            UserNotices.Notify(NotificationType.Warning, 7d, "Could not load ScriptHookDotNet mod", "The IV-SDK .NET ScriptHookDotNet mod loader got disabled because the old ScriptHookDotNet is currently installed.", "SHDN_MOD_LOADING_IS_DISABLED");
                            return false;
                        }

                        return HandleScriptHookDotNetAssemblyLoading(scriptFileInfo, assembly);
                    }

                    // Get the first class that inherites from the IVSDKDotNet.Script class
                    // TODO: Add the ability for the dev to mark more then 1 class as a IV-SDK .NET Script within an assembly?
                    Type entryPointType = assembly.GetTypes().Where(x => x.IsSubclassOf(typeof(Script))).FirstOrDefault();

                    // Could not find any classes that inherit the IVSDKDotNet.Script class
                    if (entryPointType == null)
                    {
                        Logger.LogWarningEx("Could not load IV-SDK .NET script '{0}' because the entry-point could not be found.", scriptFileInfo.FileName);
                        return false;
                    }

                    // Log
                    Logger.LogEx("Found IV-SDK .NET script '{0}' within file '{1}'.", entryPointType.FullName, scriptFileInfo.FileName);

                    // Check if script was made with an older IVSDKDotNetWrapper version and user wants to prevent older scripts from loading
                    if (Config.DoNotLoadLegacyScripts)
                    {
                        AssemblyName referencedWrapperAssembly = assembly.GetReferencedAssemblies().Where(x => x.Name == "IVSDKDotNetWrapper").FirstOrDefault();

                        // A script that does not reference the wrapper directly has no wrapper version to compare
                        if (referencedWrapperAssembly != null && referencedWrapperAssembly.Version < CLR.CLRBridge.Version)
                        {

                            Logger.LogWarningEx("Script '{0}' did not get loaded because it was created with an older version of the IVSDKDotNetWrapper.dll ({1}) and the setting 'DoNotLoadLegacyScripts' is set to true." +
                                " The current version of the IVSDKDotNetWrapper.dll is: {2}", scriptFileInfo.FileName, referencedWrapperAssembly.Version, CLR.CLRBridge.Version);

                            UserNotices.Notify(NotificationType.Error, 6d,
                                string.Format("Script {0} did not get loaded.", scriptFileInfo.FileName),
                                "Check console for details.",
                                "COULD_NOT_LOAD_SCRIPT");

                            return false;
                        }
                    }

                    // Create new FoundScript object
                    IVSDKDotNetFoundScript newScript = new IVSDKDotNetFoundScript(scriptFileInfo, assembly, entryPointType);

                    // Instantly add to active scripts list
                    AddFoundScript(newScript);

                    // Try get the script config
                    if (newScript.TryLoadScriptConfig())
                    {
                        // Check if required dependencies are present
                        if (!newScript.AreScriptConfigDependenciesPresent())
                        {
                            RemoveFoundScript(newScript);

                            // Show message to user
                            string desc = "Could not load this script because it requires some dependencies which are not present in your main directory.";
                            StringBuilder sb = new StringBuilder(desc);
                            sb.AppendLine(Environment.NewLine);
                            sb.AppendLine("Required Dependencies");
                            sb.AppendLine(string.Join(Environment.NewLine, newScript.Config.Dependencies));

                            UserNotices.Prompt(new UserPrompt() { Title = scriptFileInfo.FileName, Text = sb.ToString() });

                            Logger.LogWarningEx("Could not load IV-SDK .NET script '{0}' because there are some required dependencies missing.", scriptFileInfo.FileName);

                            return false;
                        }

                        // Check if incompatible mods are present
                        if (newScript.AreScriptConfigIncompatibleModsPresent())
                        {
                            string scriptFileName = scriptFileInfo.FileName;

                            StringBuilder sb = new StringBuilder();
                            sb.AppendLine("Not loading this script because you've some mods that are incompatible with this script.");
                            sb.Append("You can try to load this script anyway, but you might encounter some bugs or incompatibilities.");
                            sb.AppendLine(Environment.NewLine);
                            sb.AppendLine("Incompatible Modifications");
                            sb.AppendLine("- " + string.Join(", ", newScript.Config.IncompatibleMods));

                            UserNotices.Prompt(new UserPrompt()
                            {
                                Title = scriptFileInfo.FileName,
                                Text = sb.ToString(),
                                Size = new System.Numerics.Vector2(600f, 0f),
                                AlternativeText = "Load anyway",
                                OnConfirm = () =>
                                {
                                    RemoveFoundScript(newScript);
                                    Logger.LogWarningEx("Not loading IV-SDK .NET script '{0}' because you've some mods that are incompatible with this script.", scriptFileName);
                                },
                                OnAlternative = () =>
                                {
                                    Logger.LogWarningEx("User decided to load IV-SDK .NET script '{0}' anyway, even tho they have incompatible mods installed.", scriptFileName);

                                    // Construct script instantly if allowed to
                                    if (newScript.CanScriptConstructInstantly())
                                    {
                                        // Try construct the script
                                        if (!newScript.ConstructScript())
                                            RemoveFoundScript(newScript); // Construction failed. Remove from active scripts list
                                    }
                                    else
                                    {
                                        Logger.LogEx("IV-SDK .NET script '{0}' will construct at a later point.", scriptFileName);
                                    }
                                }
                            });

                            return false;
                        }
                    }

                    // Construct script instantly if allowed to
                    if (newScript.CanScriptConstructInstantly())
                    {
                        // Try construct the script
                        if (!newScript.ConstructScript())
                        {
                            RemoveFoundScript(newScript); // Construction failed. Remove from active scripts list
                            return false;
                        }
                    }
                    else
                    {
                        Logger.LogEx("IV-SDK .NET script '{0}' will construct at a later point.", scriptFileInfo.FileName);
                    }

                    return true;
                }
            }
            catch (ReflectionTypeLoadException ex)
            {
                Logger.LogError("=======================================================================================");
                Logger.LogErrorEx("A ReflectionTypeLoadException occured while trying to load script '{0}'!", scriptFileInfo.FileName);
                Logger.LogErrorEx("Details: {0}", ex);

                Exception[] exs = ex.LoaderExceptions;
                for (int i = 0; i < exs.Length; i++)
                {
                    Exception e = exs[i];
                    Logger.LogErrorEx("- LoaderException #{0}: {1}", i + 1, e);
                }
                Logger.LogError("=======================================================================================");

#if DEBUG
                // Throw on exception when manager is a debug build and a debugger is attached
                if (Debugger.IsAttached)
                    throw;
#endif
            }
            catch (Exception ex)
            {
                Logger.LogError("=======================================================================================");
                Logger.LogErrorEx("An exception occured while trying to load script '{0}'!", scriptFileInfo.FileName);
                Logger.LogErrorEx("Details: {0}", ex);
                Logger.LogError("=======================================================================================");

#if DEBUG
                // Throw on exception when manager is a debug build and a debugger is attached
                if (Debugger.IsAttached)
                    throw;
#endif
            }

            return false;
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
            if (foundScript != null)
            {
                try
                {
                    // Try send script command to target script
                    if (foundScript.RaiseScriptCommandReceived(GetFoundScript(sender), command, parameters, out object res))
                    {
                        result = res;
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    HandleScriptException(foundScript, "ScriptCommandReceived", ex);
                }
            }

            result = null;
            return false;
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

        public static void RaiseOnD3D9Frame(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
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
                    UIStyles.ResetImGuiStyle();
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
            // IV-SDK .NET scripts register their console commands with ConsoleUI instead
            RaiseInputEventOnAll("OnConsoleCommand", fs => fs.RaiseOnConsoleCommand(command, args), includeIVSDKDotNetScripts: false);
        }
        public static void RaiseBoundPhoneNumberAction(string currentNumberInput)
        {
            RaiseOnAll("BoundPhoneNumberAction", fs => fs.RaiseBoundPhoneNumberAction(currentNumberInput));
        }
        #endregion

    }
}
