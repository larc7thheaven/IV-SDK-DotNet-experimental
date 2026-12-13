using System;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using Newtonsoft.Json;

using IVSDKDotNet;
using IVSDKDotNet.Native;
using IVSDKDotNet.Attributes;

using Manager.Managers;

namespace Manager.Classes.Scripts
{
    /// <summary>
    /// An IV-SDK .NET script (<see cref="Script"/>). Constructed right after loading and driven from the game thread.
    /// </summary>
    public class IVSDKDotNetFoundScript : FoundScript
    {

        #region Variables
        public ScriptConfig Config;

        private bool initEventCalled;
        private bool hasOnFirstD3D9FrameEventBeenRaised;
        private DateTime nextTick;
        #endregion

        #region Constructor
        public IVSDKDotNetFoundScript(ScriptFileInfo fileInfo, Assembly assembly, Type entryPoint) : base(fileInfo, assembly, entryPoint)
        {
        }
        #endregion

        public override ScriptType ScriptType => ScriptType.IVSDKDotNet;

        private Script TheScript => GetScriptAs<Script>();

        protected override Guid GetScriptID()
        {
            return TheScript.ID;
        }

        #region Raisers
        public override void RaiseInitialized()
        {
            if (!initEventCalled)
            {
                TheScript.RaiseInitialized();
                initEventCalled = true;
            }
        }
        public override void RaiseUninitialize()
        {
            TheScript.RaiseUninitialize();
        }

        public override void RaiseTick()
        {
            if (!IsReady())
                return;

            Script script = TheScript;

            script.RaiseTick();

            // Raise WaitTick if can tick
            DateTime utcNow = DateTime.UtcNow;

            if (nextTick == DateTime.MinValue)
                nextTick = utcNow.AddMilliseconds(script.WaitTickInterval);

            if (!(utcNow > nextTick))
                // Tick is not allowed yet
                return;
            else
                // Set next tick
                nextTick = DateTime.UtcNow.AddMilliseconds(script.WaitTickInterval);

            script.RaiseWaitTick();
        }
        public override void RaiseGameLoad()
        {
            if (IsReady())
                TheScript.RaiseGameLoad();
        }
        public override void RaiseGameLoadPriority()
        {
            if (IsReady())
                TheScript.RaiseGameLoadPriority();
        }
        public override void RaiseMountDevice()
        {
            if (IsReady())
                TheScript.RaiseMountDevice();
        }
        public override void RaiseDrawing()
        {
            if (IsReady())
                TheScript.RaiseDrawing();
        }
        public override void RaiseProcessCamera()
        {
            if (IsReady())
                TheScript.RaiseProcessCamera();
        }
        public override void RaiseProcessAutomobile(UIntPtr vehPtr)
        {
            if (IsReady())
                TheScript.RaiseProcessAutomobile(vehPtr);
        }
        public override void RaiseProcessPad(UIntPtr padPtr)
        {
            if (IsReady())
                TheScript.RaiseProcessPad(padPtr);
        }
        public override void RaiseIngameStartup()
        {
            if (IsReady())
                TheScript.RaiseIngameStartup();
        }

        protected override void OnKeyDown(object sender, KeyEventArgs e)
        {
            Script script = TheScript;

            if (script.OnlyRaiseKeyEventsWhenInGame && IVPlayerInfo.FindThePlayerPed() == UIntPtr.Zero)
                return;

            script.RaiseKeyDown(e);
        }
        protected override void OnKeyUp(object sender, KeyEventArgs e)
        {
            Script script = TheScript;

            if (script.OnlyRaiseKeyEventsWhenInGame && IVPlayerInfo.FindThePlayerPed() == UIntPtr.Zero)
                return;

            script.RaiseKeyUp(e);
        }
        protected override object OnScriptCommandReceived(FoundScript sender, string command, object[] args)
        {
            Script senderScript = sender?.GetTheScriptObject() as Script;
            return TheScript.RaiseScriptCommandReceived(senderScript, args, command);
        }
        protected override void OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            Script script = TheScript;

            // Raise on first D3D9 frame event
            if (!hasOnFirstD3D9FrameEventBeenRaised)
            {
                script.RaiseOnFirstD3D9Frame(devicePtr);

                hasOnFirstD3D9FrameEventBeenRaised = true;
            }

            script.RaiseOnImGuiRendering(devicePtr, ctx);
        }
        #endregion

        #region Lifecycle
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // an AccessViolationException from script code is caught too, instead of ending the game
        protected override bool Construct()
        {
            // Log
            Logger.LogEx("Constructing IV-SDK .NET script: {0} ({1})...", EntryPoint.FullName, TheFileInfo.FileName);

            try
            {
                // Create new instance
                Script script = (Script)theAssembly.CreateInstance(EntryPoint.FullName);

                if (script == null)
                {
                    Logger.LogErrorEx("An unknown error occured while trying to create new instance of IV-SDK .NET script '{0}'.", TheFileInfo.FileName);
                    return false;
                }

                // Assign newly created instance to the script object
                theScriptObject = script;

                // Check if script ID is already assigned to another script
                FoundScript possibleConflictingScript = Host.FindScript(script.ID);
                if (possibleConflictingScript != null && possibleConflictingScript.TheFileInfo.FileName != TheFileInfo.FileName)
                {
                    Helper.WriteToDebugOutput(Priority.High, "ID of script '{0}' conflicts with script '{1}'!", TheFileInfo.FileName, possibleConflictingScript.TheFileInfo.FileName);
                    Host.HandleScriptIdConflict(ScriptType.IVSDKDotNet, script, EntryPoint.FullName);

                    // Disposed by HandleScriptIdConflict; without it, ID would report the other script's ID
                    theScriptObject = null;
                    return false;
                }

                // Check for script settings file
                string settingsFilePath = string.Format("{0}\\{1}.ini", CLR.CLRBridge.IVSDKDotNetScriptsPath, TheFileInfo.FileNameWithoutExtension);
                if (File.Exists(settingsFilePath))
                {
                    script.Settings = new SettingsFile(settingsFilePath);
                    script.Settings.Load();
                }

                // Check for script resource folder
                string resourceFolderPath = string.Format("{0}\\{1}", CLR.CLRBridge.IVSDKDotNetScriptsPath, TheFileInfo.FileNameWithoutExtension);
                if (Directory.Exists(resourceFolderPath))
                {
                    script.ScriptResourceFolder = resourceFolderPath;
                }
            }
            catch (Exception ex)
            {
                HandleConstructionException("IV-SDK .NET", ex);
                return false;
            }

            // Get the public fields of the script
            CollectPublicFields();

            return true;
        }
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // an AccessViolationException from script code is caught too, instead of ending the game
        protected override void OnConstructed()
        {
            // Let plugins know a new script was loaded
            Host.OnScriptLoaded(ID);

            // Raise Initialize. The script counts as constructed by now, so a fault aborts it completely
            // (Uninitialize, Dispose, its tasks) instead of leaving it half initialized outside the active list.
            try
            {
                RaiseInitialized();
            }
            catch (Exception ex)
            {
                Host.HandleScriptFault(this, "Initialized", ex, false);
            }
        }

        protected override void CollectPublicFields()
        {
            base.CollectPublicFields();

            // Get public fields of types which got the "ShowStaticFieldsInInspector" attribute
            Type[] scriptTypesWithStaticFieldsAttribute = theAssembly.GetTypes().Where(x => x.GetCustomAttribute<ShowStaticFieldsInInspector>() != null).ToArray();

            if (scriptTypesWithStaticFieldsAttribute.Length != 0)
                OtherPublicFields = new List<FieldInfo[]>();

            // Find fields of types
            for (int i = 0; i < scriptTypesWithStaticFieldsAttribute.Length; i++)
            {
                Type t = scriptTypesWithStaticFieldsAttribute[i];

                FieldInfo[] fields = t.GetFields(BindingFlags.Public | BindingFlags.Static);

                if (fields == null || fields.Length == 0)
                    continue;

                OtherPublicFields.Add(fields);
            }
        }

        protected override void SaveSettingsFile()
        {
            Script s = TheScript;

            if (s.SaveSettingsOnUnload)
                s.Settings?.Save();
        }
        protected override void DisposeScript()
        {
            TheScript.Dispose();
        }

        public override bool IsReady()
        {
            return base.IsReady() && initEventCalled;
        }

        public override bool CanBeAborted(AbortReason reason, bool forceAbort)
        {
            // Not constructed (or already disposed): nothing refuses
            if (forceAbort || TheScript == null || !TheScript.ForceNoAbort)
                return true;

            return reason == AbortReason.Manual;
        }
        #endregion

        #region Script config
        public bool TryLoadScriptConfig()
        {
            try
            {
                string rawConfig = Helper.GetContentOfEmbeddedResource(theAssembly, "scriptConfig.json");

                if (string.IsNullOrEmpty(rawConfig))
                    return false;

                // Remove all the comments from the json string
                rawConfig = string.Join(Environment.NewLine,
                    rawConfig.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None)
                    .Where(line => !line.TrimStart().StartsWith("//")));

                // Deserialize the string to a object
                Config = JsonConvert.DeserializeObject<ScriptConfig>(rawConfig);

                Logger.LogDebugEx("Loaded script config of script {0}!", TheFileInfo.FileName);
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Failed to read script config of script {0}! Details: {1}", TheFileInfo.FileName, ex);
            }

            return false;
        }
        public bool AreScriptConfigDependenciesPresent()
        {
            if (Config == null)
                return true;
            if (!Config.HasDependencyInfo())
                return true;

            int count = 0;

            // Check dependencies
            for (int i = 0; i < Config.Dependencies.Count; i++)
            {
                ScriptDependencyInfo dependencyInfo = Config.Dependencies[i];

                if (FileCacheManager.IsFilePresentWithVersionCheck(Folder.Any, dependencyInfo.FileName, dependencyInfo.SpecificVersion))
                    count++;
            }

            return count == Config.Dependencies.Count;
        }
        public bool AreScriptConfigIncompatibleModsPresent()
        {
            if (Config == null)
                return false;
            if (!Config.HasIncompatibleMods())
                return false;

            // Check incompatible mods
            for (int i = 0; i < Config.IncompatibleMods.Count; i++)
            {
                string incompatibleMod = Config.IncompatibleMods[i];

                if (FileCacheManager.IsFilePresent(Folder.Any, incompatibleMod))
                    return true;
            }

            return false;
        }

        #endregion

    }
}
