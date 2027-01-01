using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

using IVSDKDotNet;

using Manager.Common;
using Manager.Configuration;
using Manager.Files;
using Manager.ScriptHookDotNet;
using Manager.Threading;

namespace Manager.Scripts
{
    /// <summary>
    /// Loads script files: finds their entry points, checks what they need and adds them to the <see cref="ScriptManager"/>.
    /// </summary>
    internal static class ScriptLoader
    {

        /// <summary>When all scripts of a type were last loaded.</summary>
        public static DateTime LastLoadTime { get; private set; }

        #region Loading
        /// <summary>Replaces all active scripts with the ones in the script folders.</summary>
        /// <returns>False if a script file could not be loaded. One that is kept (ForceNoAbort) or skipped on purpose is no failure.</returns>
        public static bool ReloadAllScripts()
        {
            ScriptManager.ThrowIfNotInitialized(nameof(ReloadAllScripts));

            Helper.WriteToDebugOutput(Priority.Default, "- - - About to load both IV-SDK .NET and ScriptHookDotNet scripts... - - -");

            bool isIVSDKDotNetComplete = ReloadIVSDKDotNetScripts();
            bool isSHDNComplete = ReloadSHDNScripts();
            return isIVSDKDotNetComplete && isSHDNComplete;
        }
        /// <inheritdoc cref="ReloadAllScripts"/>
        public static bool ReloadIVSDKDotNetScripts()
        {
            return LoadScriptsFrom(Folder.IVSDKDotNet_Scripts, ScriptType.IVSDKDotNet, "IV-SDK .NET");
        }
        /// <returns>False if a script file could not be loaded. Having them turned off is no failure.</returns>
        public static bool ReloadSHDNScripts()
        {
            if (!AreSHDNScriptsAllowed())
                return true;

            InitSHDNManagers();
            return LoadScriptsFrom(Folder.Scripts, ScriptType.ScriptHookDotNet, "ScriptHookDotNet");
        }
        /// <summary>Replaces the active scripts of <paramref name="type"/> with the ones in <paramref name="folder"/>.</summary>
        /// <inheritdoc cref="ReloadAllScripts" path="/returns"/>
        private static bool LoadScriptsFrom(Folder folder, ScriptType type, string typeName)
        {
            ScriptManager.ThrowIfNotInitialized(nameof(LoadScriptsFrom));
            FileCacheManager.ThrowIfNotInitialized(nameof(LoadScriptsFrom));

            Helper.WriteToDebugOutput(Priority.Default, "- About to load {0} scripts... -", typeName);

            ScriptManager.AbortScripts(type, AbortReason.Manager);

            string[] files = FileCacheManager.GetCachedFiles(folder).OrderBy(x => Path.GetFileName(x)).ToArray();
            LoadScriptResult[] results = files.Select(LoadAssembly).ToArray();
            int count = results.Count(x => x == LoadScriptResult.Loaded);

            Logger.LogEx("Finished loading {0} {1} script(s).", count, typeName);

            LastLoadTime = DateTime.Now;
            return !results.Contains(LoadScriptResult.Failed);
        }

        /// <summary>
        /// Checks if ScriptHookDotNet scripts may be loaded, and tells the user when something else prevents it.
        /// </summary>
        private static bool AreSHDNScriptsAllowed()
        {
            if (CLR.CLRBridge.DisableScriptHookDotNetLoading)
            {
                UserNotices.Notify(NotificationType.Warning, 7d, "Could not load ScriptHookDotNet mods", "The IV-SDK .NET ScriptHookDotNet mod loader got disabled because the old ScriptHookDotNet is currently installed.", "SHDN_MOD_LOADING_IS_DISABLED");
                return false;
            }
            if (!Config.LoadScriptHookDotNetScripts)
            {
                Logger.LogDebug("Not loading ScriptHookDotNet scripts because LoadScriptHookDotNetScripts is turned off.");
                return false;
            }

            return SHDNManager.IsScriptHookDotNetUsable; // SHDNManager logged why when it is not
        }
        /// <summary>Called before each load of ScriptHookDotNet scripts, because the setting that allows them can be turned on while the game runs.</summary>
        private static void InitSHDNManagers()
        {
            SHDNManager.Init();
            SHDNContentCacheManager.Init();
        }

        /// <summary>
        /// Loads the script file <paramref name="name"/> from the cached script folders. Names are only matched against
        /// files already in those folders, so a path in <paramref name="name"/> cannot load anything from elsewhere.
        /// </summary>
        public static LoadScriptResult LoadScript(string name)
        {
            ScriptManager.ThrowIfNotInitialized(nameof(LoadScript));

            if (ScriptManager.GetFoundScript(name) != null)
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

            LoadScriptResult result = LoadAssembly(scriptPath);
            if (result == LoadScriptResult.Loaded)
                Logger.LogEx("Script {0} got loaded!", name);

            return result;
        }
        public static LoadScriptResult LoadAssembly(string path)
        {
            ScriptManager.ThrowIfNotInitialized(nameof(LoadAssembly));

            if (string.IsNullOrWhiteSpace(path))
                return LoadScriptResult.Failed;

            ScriptFileInfo scriptFileInfo = new ScriptFileInfo(path);

            if (!scriptFileInfo.Parse())
                return LoadScriptResult.Failed;

            if (ScriptManager.GetFoundScript(scriptFileInfo.FileNameWithoutExtension) != null)
            {
                Logger.LogWarningEx("Not loading script '{0}' because it is already loaded.", scriptFileInfo.FileName);
                return LoadScriptResult.AlreadyLoaded;
            }
            if (scriptFileInfo.ScriptType == ScriptType.ScriptHookDotNet)
            {
                if (!AreSHDNScriptsAllowed())
                    return LoadScriptResult.Skipped;

                InitSHDNManagers();
            }

            try
            {
                Assembly assembly;
                using (FileStream fs = scriptFileInfo.OpenStream())
                    assembly = Assembly.Load(Helper.GetByteArray(fs)); // from memory, so the file can be replaced while the game runs

                return RegisterScripts(scriptFileInfo, assembly);
            }
            catch (Exception ex) when (AssemblyLoadErrors.Handle("script", scriptFileInfo.FileName, ex))
            {
                return LoadScriptResult.Failed;
            }
        }
        #endregion

        #region Registering
        /// <summary>Adds the scripts of <paramref name="assembly"/> to the active ones. The caller handles an exception of a constructor.</summary>
        internal static LoadScriptResult RegisterScripts(ScriptFileInfo scriptFileInfo, Assembly assembly)
        {
            return scriptFileInfo.ScriptType == ScriptType.ScriptHookDotNet
                ? RegisterScriptsFromSHDNAssembly(scriptFileInfo, assembly)
                : RegisterScriptFromIVSDKDotNetAssembly(scriptFileInfo, assembly);
        }
        private static LoadScriptResult RegisterScriptsFromSHDNAssembly(ScriptFileInfo scriptFileInfo, Assembly assembly)
        {
            Type[] entryPointTypes = assembly.GetTypes().Where(x => x.IsSubclassOf(typeof(GTA.Script))).ToArray();

            if (entryPointTypes.Length == 0)
            {
                Logger.LogWarningEx("Could not load ScriptHookDotNet script '{0}' because no entry-point could be found.", scriptFileInfo.FileName);
                return LoadScriptResult.Failed;
            }

            for (int i = 0; i < entryPointTypes.Length; i++)
            {
                Type entryPointType = entryPointTypes[i];

                Logger.LogEx("Found ScriptHookDotNet script '{0}' within file '{1}'. It will construct at a later point.", entryPointType.FullName, scriptFileInfo.FileName);

                // In the list before the script is constructed: its constructor calls back into Main.SHDN_LateInitializeScript,
                // which looks it up there
                ScriptManager.AddFoundScript(new SHDNFoundScript(scriptFileInfo, assembly, entryPointType));
            }

            return LoadScriptResult.Loaded;
        }
        private static LoadScriptResult RegisterScriptFromIVSDKDotNetAssembly(ScriptFileInfo scriptFileInfo, Assembly assembly)
        {
            // Get the first class that inherites from the IVSDKDotNet.Script class
            // TODO: Add the ability for the dev to mark more then 1 class as a IV-SDK .NET Script within an assembly?
            Type entryPointType = assembly.GetTypes().FirstOrDefault(x => x.IsSubclassOf(typeof(Script)));

            if (entryPointType == null)
            {
                Logger.LogWarningEx("Could not load IV-SDK .NET script '{0}' because the entry-point could not be found.", scriptFileInfo.FileName);
                return LoadScriptResult.Failed;
            }

            Logger.LogEx("Found IV-SDK .NET script '{0}' within file '{1}'.", entryPointType.FullName, scriptFileInfo.FileName);

            if (Config.DoNotLoadLegacyScripts && IsMadeForOlderWrapper(scriptFileInfo, assembly))
                return LoadScriptResult.Skipped;

            IVSDKDotNetFoundScript newScript = new IVSDKDotNetFoundScript(scriptFileInfo, assembly, entryPointType);

            // Added before it is constructed: the script's constructor already uses the manager, which looks the script up in this list
            ScriptManager.AddFoundScript(newScript);

            try
            {
                if (newScript.TryLoadScriptConfig())
                {
                    if (!newScript.AreScriptConfigDependenciesPresent())
                    {
                        ScriptManager.RemoveFoundScript(newScript);
                        ReportMissingDependencies(newScript);
                        return LoadScriptResult.Failed;
                    }

                    if (newScript.AreScriptConfigIncompatibleModsPresent())
                    {
                        PromptAboutIncompatibleMods(newScript);
                        return LoadScriptResult.Skipped;
                    }
                }

                return ConstructOrRemove(newScript);
            }
            catch
            {
                // Otherwise a script that never got constructed stays in the list, and loading it again reports "already loaded"
                ScriptManager.RemoveFoundScript(newScript);
                throw;
            }
        }
        /// <summary>Checks if the script was built against an older IVSDKDotNetWrapper, and tells the user when it was.</summary>
        private static bool IsMadeForOlderWrapper(ScriptFileInfo scriptFileInfo, Assembly assembly)
        {
            AssemblyName referencedWrapperAssembly = assembly.GetReferencedAssemblies().FirstOrDefault(x => x.Name == "IVSDKDotNetWrapper");

            // A script that does not reference the wrapper directly has no wrapper version to compare
            if (referencedWrapperAssembly == null || referencedWrapperAssembly.Version >= CLR.CLRBridge.Version)
                return false;

            Logger.LogWarningEx("Script '{0}' did not get loaded because it was created with an older version of the IVSDKDotNetWrapper.dll ({1}) and the setting 'DoNotLoadLegacyScripts' is set to true." +
                " The current version of the IVSDKDotNetWrapper.dll is: {2}", scriptFileInfo.FileName, referencedWrapperAssembly.Version, CLR.CLRBridge.Version);

            UserNotices.Notify(NotificationType.Error, 6d,
                string.Format("Script {0} did not get loaded.", scriptFileInfo.FileName),
                "Check console for details.",
                "COULD_NOT_LOAD_SCRIPT");

            return true;
        }
        private static void ReportMissingDependencies(IVSDKDotNetFoundScript script)
        {
            string fileName = script.TheFileInfo.FileName;

            StringBuilder sb = new StringBuilder("Could not load this script because it requires some dependencies which are not present in your main directory.");
            sb.AppendLine(Environment.NewLine);
            sb.AppendLine("Required Dependencies");
            sb.AppendLine(string.Join(Environment.NewLine, script.Config.Dependencies));

            UserNotices.Prompt(new UserPrompt() { Title = fileName, Text = sb.ToString() });

            Logger.LogWarningEx("Could not load IV-SDK .NET script '{0}' because there are some required dependencies missing.", fileName);
        }
        /// <summary>Asks the user whether to load the script anyway. It stays in the active list, not constructed, until they answered.</summary>
        private static void PromptAboutIncompatibleMods(IVSDKDotNetFoundScript script)
        {
            string fileName = script.TheFileInfo.FileName;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Not loading this script because you've some mods that are incompatible with this script.");
            sb.Append("You can try to load this script anyway, but you might encounter some bugs or incompatibilities.");
            sb.AppendLine(Environment.NewLine);
            sb.AppendLine("Incompatible Modifications");
            sb.AppendLine("- " + string.Join(", ", script.Config.IncompatibleMods));

            UserNotices.Prompt(new UserPrompt()
            {
                Title = fileName,
                Text = sb.ToString(),
                Size = new System.Numerics.Vector2(600f, 0f),
                AlternativeText = "Load anyway",
                // The answer comes from the render thread
                OnConfirm = () => MainThreadQueues.QueueScriptControl(() =>
                {
                    ScriptManager.RemoveFoundScript(script);
                    Logger.LogWarningEx("Not loading IV-SDK .NET script '{0}' because you've some mods that are incompatible with this script.", fileName);
                }),
                OnAlternative = () => MainThreadQueues.QueueScriptControl(() =>
                {
                    // The scripts can have been reloaded while the prompt was open
                    if (script.RemovedFromManager)
                        return;

                    Logger.LogWarningEx("User decided to load IV-SDK .NET script '{0}' anyway, even tho they have incompatible mods installed.", fileName);
                    ConstructOrRemove(script);
                })
            });
        }
        /// <summary>Constructs the script, and removes it from the active scripts when that fails.</summary>
        private static LoadScriptResult ConstructOrRemove(IVSDKDotNetFoundScript script)
        {
            if (script.ConstructScript())
                return LoadScriptResult.Loaded;

            ScriptManager.RemoveFoundScript(script);
            return LoadScriptResult.Failed;
        }
        #endregion

    }
}
