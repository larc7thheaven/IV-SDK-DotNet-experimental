using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using Newtonsoft.Json;

using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Internal;
using IVSDKDotNet.Manager;
using IVSDKDotNet.Native;

using Manager.Classes;
using Manager.Classes.Remote;
using Manager.Classes.Scripts;
using Manager.Classes.Threading;
using Manager.Extensions;
using Manager.Managers;
using Manager.NativeCalls;
using Manager.ScriptHookDotNet;
using Manager.UI;

namespace Manager
{
    public class Main : ManagerScript
    {

        #region Variables
        internal static Main Instance;

        // Lists
        private readonly ConcurrentQueue<ImPopup> pendingPopups = new ConcurrentQueue<ImPopup>(); // added from any thread, shown on the render thread

        // Managers
        internal RemoteConnectionManager ConnectionManager { get; private set; }

        // Hooks
        private KeyWatchDog keyWatchDog;

        // Threading
        private GenericThread drawThread;

        // Rendering
        private ImPopup currentPopup;

        // Other
        public UpdateChecker UpdateChecker { get; private set; }
        internal SupportersDownload Supporters { get; } = new SupportersDownload();
        public Process GTAIVProcess { get; private set; }
        private ImGuiIV_DrawingContext globalDrawCtx;

        private bool isShuttingDown;
        private bool wasLoadingMessageShown;
        private bool allowDrawing;
        public bool FirstFrame { get; private set; } = true;
        public bool IsGTAIVWindowInFocus { get; private set; }
        /// <summary>The focus state scripts were last told with RAGE.OnWindowFocusChanged.</summary>
        public bool LastReportedFocus { get; private set; }
        private bool wasBoundPhoneNumbersProcessed;
        private int shdnProcessErrorCount;
        private bool wasFocusPauseLogged;
        private readonly FrameEventHold frameEventHold = new FrameEventHold(Classes.PlayerPedHandle.Get, Classes.PlayerPedHandle.Exists);

        // How long the loading screen waits for all scripts to construct before the game continues anyway
        private const int ScriptConstructionTimeoutSeconds = 120;

        // Updated every frame by the main thread tick; fields because the natives write them through out parameters
        private int playerPedHandle;
        private int playerVehicleHandle;
        public int PlayerPedHandle => playerPedHandle;
        public int PlayerVehicleHandle => playerVehicleHandle;

        #endregion

        #region Events

        // Assembly
        private Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            AssemblyName assemblyName = new AssemblyName(args.Name);

            if (assemblyName.Name.EndsWith(".resources", StringComparison.Ordinal))
            {
                Helper.WriteToDebugOutput(Priority.Default, "Was searching for a resources file with the name {0}. Skipping.", assemblyName.Name);
                return null;
            }

            string assemblyFileName = string.Concat(assemblyName.Name, ".dll");

            Helper.WriteToDebugOutput(Priority.Default, "Trying to resolve dependency {0} ({1}) for assembly {2}", assemblyName.Name, assemblyFileName, args.RequestingAssembly == null ? "UNKNOWN" : args.RequestingAssembly.FullName);

            string assemblyFullPath = FileCacheManager.GetFullPathOfCachedFile(assemblyFileName);

            if (File.Exists(assemblyFullPath))
            {
                Helper.WriteToDebugOutput(Priority.Default, "Found dependency {0} in the file cache! FullPath: {1}", assemblyFileName, assemblyFullPath);
                return Assembly.UnsafeLoadFrom(assemblyFullPath);
            }
            else
            {
                Helper.WriteToDebugOutput(Priority.Default, "Could not find required dependency {0}! Game might crash!", assemblyFileName, assemblyFullPath);
                Logger.LogErrorEx("Could not find required dependency {0}! Game might crash!", assemblyFileName);
            }

            return null;
        }

        // UpdateChecker
        private void UpdateChecker_VersionCheckFailed(Exception e)
        {
            UserNotices.Notify(NotificationType.Error, 5d, "An error occured while checking for IV-SDK .NET updates", "Check the IV-SDK .NET console for more details.", "UPDATE_CHECK_FAILED");
            Logger.LogErrorEx("Error while checking for updates. Details: {0}", e);
        }
        private void UpdateChecker_VersionCheckCompleted(UpdateChecker.VersionCheckInfo result)
        {
            if (result.NewVersionAvailable)
            {
                UserNotices.Notify(NotificationType.Default, 7d, "New IV-SDK .NET update available!", string.Format("Version {0} of IV-SDK .NET is available to download.", result.NewVersion), "NEW_UPDATE_AVAILABLE");
                Logger.LogEx("Version {0} of IV-SDK .NET is available!", result.NewVersion);
            }
            else
            {
                Logger.Log("There is currently no new IV-SDK .NET update available.");

                if (!result.IsSilentCheck)
                    UserNotices.Notify(NotificationType.Default, 7d, "No new IV-SDK .NET update available", "There is currently no new IV-SDK .NET update available.", "NO_NEW_UPDATE_AVAILABLE");
            }
        }

        #endregion

        #region Constructor
        public Main()
        {
            Instance = this;

            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;

            // Before everything else: the plugins load right after this constructor and need the settings
            Config.ApplySettings(CLR.CLRBridge.Settings);

            // UI
            NotificationUI.Init();

            ConsoleUI.Init();
            ConsoleUI.OnConsoleCommand += Console_OnConsoleCommand;

            UserNotices.NotificationRequested += NotificationUI.Show;
            UserNotices.PromptRequested += ShowUserPrompt;

            // Managers. Boot order (the creation and loading paths throw when it is broken):
            // - ThreadManager before the draw thread below and before any script thread is created.
            // - FileCacheManager before scripts or plugins are loaded (LoadScripts/LoadPlugins, called by the wrapper after this constructor).
            // - SHDNManager and SHDNContentCacheManager only in InitializationFinished, once the game settings exist.
            // Shutdown stops ThreadManager last, after every user of its threads.
            DelayedActionManager.Init();
            FileCacheManager.Init();
            PluginManager.Init();
            ConnectionManager = new RemoteConnectionManager(new GameApiHost());
            ScriptManager.Init();
            ThreadManager.Init();

            ManagedNativeCaller.Init();

            // Hooks
            keyWatchDog = new KeyWatchDog();
            keyWatchDog.KeyDown += KeyWatchDog_KeyDown;
            keyWatchDog.KeyUp += KeyWatchDog_KeyUp;

            // Methods of the wrapper the manager only finds via reflection. Before any script or plugin gets loaded
            Reflection.Init();

            // Threading
            drawThread = new GenericThread(() =>
            {
                ThreadManager.StoreCurrentThreadTlsContext();
                ThreadManager.ChangeTlsContextOfCurrentThreadToContextOfTargetThread(GameThread.RenderThread);

                // Always give the thread its own context back, also when drawing throws
                try
                {
                    if (!frameEventHold.ShouldHoldOnOtherThread())
                        ScriptManager.RaiseOnD3D9Frame(RAGE.GetDirect3DDevice9(), globalDrawCtx);
                }
                finally
                {
                    ThreadManager.RestoreTlsContextForCurrentThread();
                }
            });
            drawThread.BlockWait = true;
            ThreadManager.TryRegisterThread(drawThread, "IV-SDK .NET Draw Thread");
            drawThread.Launch();

            // Other
            UpdateChecker = new UpdateChecker(CLR.CLRBridge.Version.ToString(), "https://www.dropbox.com/s/smaz6ij8dkzd7nh/version.txt?dl=1");
            UpdateChecker.VersionCheckFailed +=     UpdateChecker_VersionCheckFailed;
            UpdateChecker.VersionCheckCompleted +=  UpdateChecker_VersionCheckCompleted;

            GTAIVProcess = Process.GetCurrentProcess();

            // Scripts and hotkeys pause while the window is not in focus, so this also is how long they stay paused after it got the focus back
            TaskManager.StartTimer(Guid.Empty, 250, () =>
            {
                IsGTAIVWindowInFocus = GTAIVProcess.IsInFocus();

                if (IsGTAIVWindowInFocus != LastReportedFocus)
                {
                    Reflection.RaiseOnWindowFocusChanged(IsGTAIVWindowInFocus);
                    LastReportedFocus = IsGTAIVWindowInFocus;
                }
            });

            AnniversaryEvents.Init();

            StartupNotices.ShowWelcomeOnFirstStart();

#if PREVIEW
            StartupNotices.ShowPreviewNoticeOncePerVersion();
#endif
        }
        #endregion

        #region Raisers
        /// <summary>
        /// True while scripts have to pause because the game is not in focus (Scripts.PauseExecutionWhenNotInFocus). Never during a
        /// network game (also not when a script makes the game believe in one through GameHooks): the other machines go on, so a
        /// script that stops answering them only because of an Alt+Tab would lose its connection.
        /// </summary>
        private bool ArePausedBecauseUnfocused()
        {
            if (!Config.PauseScriptExecutionWhenNotInFocus || IsGTAIVWindowInFocus)
                return false;

            return !IVNetwork.IsNetworkSession() && !IVNetwork.IsNetworkGameRunning();
        }

        /// <summary>
        /// Shows the loading screen until the constructors of all scripts are done. Whatever happens, the game continues after it.
        /// </summary>
        private void ConstructScriptsBehindLoadingScreen()
        {
            Natives.PAUSE_GAME();
            Natives.TRIGGER_LOADING_MUSIC_ON_NEXT_FADE();
            Natives.FORCE_LOADING_SCREEN(true);

            // Store and replace text of text label
            string originalText = IVText.TheIVText.Get(0x5B52D1DE, string.Empty);
            string shownLoadingText = null;
            void ShowLoadingText(string text)
            {
                if (text == shownLoadingText)
                    return;

                shownLoadingText = text;
                IVText.TheIVText.ReplaceTextOfTextLabel(0x5B52D1DE, text);
            }

            try
            {
                ShowLoadingText("Waiting for scripts to finish constructing...");

                // Unnecessary, but i do like the user to atleast see the text once so they know the scripts are currently constructing
                // Also they get to hear the loading music which is nice (even tho it kicks in relatively late, but i deffo dont want to wait just for the music to begin)
                ThreadManager.ForceWaitWhileProcessingWindowMessages(TimeSpan.FromSeconds(3d));

                // Launching the script threads will start to construct all scripts that have not been constructed yet
                ScriptManager.CreateAndLaunchAllScriptThreads();

                // Wait for all scripts to finish constructing so that this method is not leaving the stack and
                // potentionally corrupt certain things because the gtathread is switching from the dummy thread
                // back to its original thread.
                // Never wait forever: a constructor that deadlocks or never returns would otherwise keep the game on this
                // loading screen. After the timeout the game continues; such scripts start once their constructor returns.
                DateTime constructDeadline = DateTime.UtcNow.AddSeconds(ScriptConstructionTimeoutSeconds);
                while (!ScriptManager.AreAllScriptsConstructed())
                {
                    if (DateTime.UtcNow > constructDeadline)
                    {
                        string[] stillConstructing = ScriptManager.GetActiveScriptsSnapshot()
                            .Where(x => !x.RemovedFromManager && !x.WasConstructed())
                            .Select(x => x.TheFileInfo.FileName)
                            .ToArray();

                        Logger.LogWarningEx("Stopped waiting for scripts to finish constructing after {0} seconds. Still constructing: {1}. The game continues; these scripts start when their constructor returns.",
                            ScriptConstructionTimeoutSeconds, string.Join(", ", stillConstructing));
                        break;
                    }

                    IVGrcWindow.ProcessWindowMessage(); // Keep processing window messages so the OS doesnt think the game froze

                    ScriptManager.GetConstructedScriptsCount(out int constructedScripts, out int scriptsToConstruct);
                    ShowLoadingText(string.Format("Constructed {0} out of {1} scripts...", constructedScripts, scriptsToConstruct));

                    ScriptManager.TickAllScriptThreads(50); // Keep them threads tickin'
                    System.Threading.Thread.Sleep(1);
                }
            }
            finally
            {
                Natives.UNPAUSE_GAME();
                Natives.PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_GAME_INFO_BEEP_LEFT");
                Natives.PLAY_SOUND_FRONTEND(-1, "GENERAL_FRONTEND_GAME_INFO_BEEP_RIGHT");
                Natives.FORCE_LOADING_SCREEN(false);

                // Restore text of text label back to original
                if (shownLoadingText != null)
                    IVText.TheIVText.ReplaceTextOfTextLabel(0x5B52D1DE, originalText);
            }
        }
        public override void RaiseTick()
        {
            if (isShuttingDown)
                return;
            
            ThreadManager.ProcessMainThread();

            if (ArePausedBecauseUnfocused())
            {
                if (!wasFocusPauseLogged)
                {
                    wasFocusPauseLogged = true;
                    Logger.Log("[Manager] Scripts are paused while the GTA IV window is not in focus (only logged once). A script with its own network connection, such as a co-op mod, can time out meanwhile: set PauseExecutionWhenNotInFocus to false in the Scripts section of IVSDKDotNet\\config.ini to keep scripts running.");
                }
                return;
            }

            // Store the handle of the player ped and vehicle
            Natives.GET_PLAYER_CHAR(Natives.CONVERT_INT_TO_PLAYERINDEX(Natives.GET_PLAYER_ID()), out playerPedHandle);
            Natives.GET_CAR_CHAR_IS_USING(playerPedHandle, out playerVehicleHandle);

            // A failure here (e.g. a MissingMethodException from a wrong ScriptHookDotNet.dll, see
            // SHDNManager.CheckScriptHookDotNetBinding) must not skip the rest of this tick: plugins and scripts below.
            try
            {
                SHDNManager.Process(PlayerPedHandle, PlayerVehicleHandle);
            }
            catch (Exception ex)
            {
                shdnProcessErrorCount++;
                if (shdnProcessErrorCount <= 5 || shdnProcessErrorCount % 600 == 0)
                    Logger.LogErrorEx("[Manager] ScriptHookDotNet processing failed (occurrence {0}); the other scripts keep running. Details: {1}", shdnProcessErrorCount, ex);
            }

            AnniversaryEvents.Process(PlayerPedHandle);

            // Start constructing all scripts
            if (!wasLoadingMessageShown && !Natives.IS_SCREEN_FADED_OUT() && !ScriptManager.AreAllScriptsConstructed())
            {
                wasLoadingMessageShown = true;

                ConstructScriptsBehindLoadingScreen();
            }

            PluginManager.RaiseTick();

            ScriptManager.RaiseTick();

            // The scripts ticked: see if the per-frame events can go to them again
            frameEventHold.OnScriptsTicked();

            // Process bound phone numbers of scripts
            IVPhoneInfo phoneInfo = IVPhoneInfo.ThePhoneInfo;

            if (phoneInfo != null)
            {
                switch ((ePhoneState)phoneInfo.State)
                {
                    case ePhoneState.Hidden:

                        wasBoundPhoneNumbersProcessed = false;

                        break;

                    case ePhoneState.CalledNumberBusy:

                        if (!wasBoundPhoneNumbersProcessed)
                        {

                            ScriptManager.RaiseBoundPhoneNumberAction(phoneInfo.CurrentNumberInput);

                            wasBoundPhoneNumbersProcessed = true;
                        }

                        break;
                }
            }
        }
        public override void RaiseGameLoad()
        {
            PluginManager.RaiseGameLoad();

            ScriptManager.RaiseGameLoad();
        }
        public override void RaiseGameLoadPriority()
        {
            PluginManager.RaiseGameLoadPriority();

            ScriptManager.RaiseGameLoadPriority();
        }
        public override void RaiseMountDevice()
        {
            PluginManager.RaiseMountDevice();

            ScriptManager.RaiseMountDevice();
        }
        public override void RaiseDrawing()
        {
            if (ArePausedBecauseUnfocused())
                return;
            if (frameEventHold.ShouldHoldOnOtherThread())
                return;

            ScriptManager.RaiseDrawing();
        }
        public override void RaiseProcessCamera()
        {
            if (ArePausedBecauseUnfocused())
                return;
            if (frameEventHold.ShouldHold())
                return;

            ScriptManager.RaiseProcessCamera();
        }
        public override void RaiseProcessAutomobile(UIntPtr vehPtr)
        {
            if (ArePausedBecauseUnfocused())
                return;
            if (frameEventHold.ShouldHold())
                return;

            ScriptManager.RaiseProcessAutomobile(vehPtr);
        }
        public override void RaiseProcessPad(UIntPtr padPtr)
        {
            ThreadManager.StoreGameThreadData(GameThread.MainThread);

            ConnectionManager.Update();
            ThreadManager.ProcessScriptControlQueue();

            if (ArePausedBecauseUnfocused())
                return;

            if (FirstFrame)
            {
                if (Config.EnableAutomaticUpdateCheck)
                    UpdateChecker.CheckForUpdates(true);

                Supporters.Start();
                FirstFrame = false;
            }

            if (keyWatchDog != null)
                keyWatchDog.Process();

            if (!frameEventHold.ShouldHold())
                ScriptManager.RaiseProcessPad(padPtr);
        }
        public override void RaiseOnD3D9Frame(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            if (!ImGuiIV.WasImGuiInitialized || !allowDrawing || isShuttingDown)
                return;

            // Adjust global font scale dynamically
            ImGuiIV_IO imguiIO = ImGuiIV.GetIO();
            imguiIO.FontGlobalScale = Config.GetUsableFontScale();

            globalDrawCtx = ctx;

            ThreadManager.StoreGameThreadData(GameThread.RenderThread);

            DelayedActionManager.Process();

            // Reset ImGui style to default for script/plugin windows
            ImGuiStyleReset.Apply();

            PluginManager.RaiseOnImGuiGlobalRenderingEvent(devicePtr, ctx);

            // Allow the draw thread to tick which then allows every script do be able to draw stuff
            drawThread.TickNow();

            if (Config.UseCustomThemeForManagerAndConsole)
                UIStyles.SetImGuiPurpleStyle();

            if (currentPopup == null)
            {
                if (pendingPopups.TryDequeue(out currentPopup))
                    currentPopup.Open();
            }
            else
            {
                if (!currentPopup.Show())
                    currentPopup = null;
            }

            ConsoleUI.DoUI();
            NotificationUI.DoUI();
            ManagerUI.DoUI(devicePtr);
        }
        public override void RaiseOnBeforeNewImGuiFrame(IntPtr devicePtr)
        {
            if (!ImGuiIV.WasImGuiInitialized || !allowDrawing)
                return;

            SHDNManager.OnBeforeNewImGuiFrame();
        }
        public override void RaiseIngameStartup()
        {
            wasLoadingMessageShown = false;

            frameEventHold.BeginForLoading();

            if (Config.ReloadScriptsOnReload)
                ScriptLoader.LoadIVSDKDotNetScripts();

            // ScriptHookDotNet scripts need to be reloaded
            ScriptLoader.LoadSHDNScripts();

            ScriptManager.RaiseIngameStartup();
        }

        private void KeyWatchDog_KeyDown(object sender, KeyEventArgs e)
        {
            if (Config.PauseScriptExecutionWhenNotInFocus && !IsGTAIVWindowInFocus)
                return;

            KeyChecker.CheckAll(e);

            if (Config.DisableKeyEvents)
                return;

            // KeyUp always goes through, so no key stays held in a script
            if (frameEventHold.ShouldHold())
                return;

            ScriptManager.RaiseKeyDown(sender, e);
        }
        private void KeyWatchDog_KeyUp(object sender, KeyEventArgs e)
        {
            if (Config.PauseScriptExecutionWhenNotInFocus && !IsGTAIVWindowInFocus)
                return;

            if (Config.DisableKeyEvents)
                return;

            ScriptManager.RaiseKeyUp(sender, e);
        }

        private void Console_OnConsoleCommand(string command, string[] args)
        {
            ScriptManager.RaiseOnConsoleCommand(command, args);
        }
        #endregion

        private void ShowUserPrompt(UserPrompt prompt)
        {
            pendingPopups.Enqueue(new ImPopup(prompt));
        }

        #region Overrides

        #region Manager Stuff
        public override void InitializationFinished(SettingsFile settings)
        {
            // Late initialize SHDN stuff
            SHDNManager.LoadIncludedScriptHookDotNetAssembly();
            if (!SHDNManager.ScriptHookDotNetHasExpectedMembers)
            {
                // Another ScriptHookDotNet (e.g. the standalone one) is in use and runs the ScriptHookDotNet scripts itself.
                // The scripts IV-SDK .NET already found must not be constructed a second time against it.
                ScriptManager.AbortScripts(ScriptType.ScriptHookDotNet, AbortReason.Manager);
                Logger.LogWarning("[Manager] IV-SDK .NET does not run ScriptHookDotNet scripts this session because another ScriptHookDotNet is in use. Set LoadScriptHookDotNetScripts=false in IVSDKDotNet\\config.ini to keep it that way without these messages.");
            }
            // Start the API server (does nothing unless API.AllowConnections is set)
            ConnectionManager.Start(false);

            if (!Config.DisableScriptLoadOnStartup)
            {
                ScriptLoader.LoadAllScripts();
            }

            allowDrawing = true;
        }
        public override void Shutdown()
        {
            // Tell all plugins that the manager is shutting down
            RunShutdownStep(PluginManager.RaiseOnShutdown);

            Logger.LogDebug("Manager is starting to shut down...");

            isShuttingDown = true;

            RunShutdownStep(ConnectionManager.Dispose);
            RunShutdownStep(() => ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true));
            RunShutdownStep(() => PluginManager.UnloadPlugins(AbortReason.Manager, false));
            RunShutdownStep(ConsoleUI.Shutdown);
            RunShutdownStep(NotificationUI.Shutdown);
            RunShutdownStep(() =>
            {
                keyWatchDog?.Dispose();
                keyWatchDog = null;
            });
            RunShutdownStep(() => TaskManager.StopAll(TimeSpan.FromSeconds(3.5d)));
            RunShutdownStep(() =>
            {
                UserNotices.NotificationRequested -= NotificationUI.Show;
                UserNotices.PromptRequested -= ShowUserPrompt;
                while (pendingPopups.TryDequeue(out ImPopup _)) { }
            });
            RunShutdownStep(DelayedActionManager.Shutdown);
            // The resolver looks assemblies up in the file cache, which is gone after this
            AppDomain.CurrentDomain.AssemblyResolve -= CurrentDomain_AssemblyResolve;
            RunShutdownStep(FileCacheManager.Shutdown);
            RunShutdownStep(MinHookManager.Shutdown);
            RunShutdownStep(ScriptManager.Shutdown);
            RunShutdownStep(PluginManager.Shutdown);
            RunShutdownStep(SHDNContentCacheManager.Shutdown);
            RunShutdownStep(SHDNManager.Shutdown);
            RunShutdownStep(ThreadManager.Shutdown);

            Logger.LogDebug("Manager finished its shutting down process!");
        }
        /// <summary>A step that fails must not skip the ones after it, such as saving the settings of the scripts.</summary>
        private static void RunShutdownStep(Action step)
        {
            try
            {
                step();
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Error while shutting down the manager script! Details: {0}", ex);
            }
        }
        #endregion

        #region Script Stuff
        public override void LoadScripts()
        {
            ScriptLoader.LoadAllScripts();
        }

        public override bool AbortScript(Guid id)
        {
            return ScriptManager.AbortScript(id, AbortReason.Script, true);
        }

        public override Script GetScript(Guid id)
        {
            return ScriptManager.GetIVSDKDotNetScript(id);
        }
        public override Script GetScript(string name)
        {
            return ScriptManager.GetIVSDKDotNetScript(name);
        }
        // 'Running' for API callers means the script can receive events: constructed, not stopped and (IV-SDK .NET) initialized
        public override bool IsScriptRunning(Guid id)
        {
            return ScriptManager.IsScriptRunning(id);
        }
        public override bool IsScriptRunning(string name)
        {
            return ScriptManager.IsScriptRunning(name);
        }

        public override bool IsIVSDKDotNetScript(Guid id)
        {
            FoundScript script = ScriptManager.GetFoundScript(id);
            return script != null && script.IsIVSDKDotNetScript;
        }
        public override bool IsIVSDKDotNetScript(string name)
        {
            FoundScript script = ScriptManager.GetFoundScript(name);
            return script != null && script.IsIVSDKDotNetScript;
        }

        public override string GetScriptName(Guid id)
        {
            return ScriptManager.GetFoundScript(id)?.GetEntryPointName() ?? string.Empty;
        }
        public override string GetScriptFullPath(Guid id)
        {
            return ScriptManager.GetFoundScript(id)?.TheFileInfo.FullPath ?? string.Empty;
        }
        public override int GetActiveScriptsCount()
        {
            return ScriptManager.GetActiveScriptsCount();
        }

        public override bool SendScriptCommand(Guid sender, Guid toScript, string command, object[] parameters, out object result)
        {
            return ScriptManager.SendScriptCommand(sender, toScript, command, parameters, out result);
        }
        public override bool SendScriptCommand(Guid sender, string toScript, string command, object[] parameters, out object result)
        {
            return ScriptManager.SendScriptCommand(sender, toScript, command, parameters, out result);
        }

        public override Guid StartNewTask(Guid forScript, Func<object> funcToExecute, Action<object> continueWithAction)
        {
            FoundScript s = ScriptManager.GetFoundScript(forScript);
            return s == null ? Guid.Empty : s.StartTask(funcToExecute, continueWithAction);
        }
        public override Guid StartNewTimer(Guid forScript, int interval, Action actionToExecute)
        {
            FoundScript s = ScriptManager.GetFoundScript(forScript);
            return s == null ? Guid.Empty : s.StartTimer(interval, actionToExecute);
        }
        #endregion

        #region Plugin
        public override void LoadPlugins()
        {
            PluginManager.LoadPlugins();
        }

        public override bool SendPluginCommand(bool isSenderAPlugin, Guid sender, Guid toPlugin, string command, object[] parameters, out object result)
        {
            return PluginManager.SendPluginCommand(isSenderAPlugin, sender, toPlugin, command, parameters, out result);
        }
        public override bool SendPluginCommand(bool isSenderAPlugin, Guid sender, string toPlugin, string command, object[] parameters, out object result)
        {
            return PluginManager.SendPluginCommand(isSenderAPlugin, sender, toPlugin, command, parameters, out result);
        }
        #endregion

        #region Direct3D9 Stuff

        // Texture stuff
        public override void Direct3D9_RegisterScriptTexture(string forScript, IntPtr ptr)
        {
            ScriptManager.RegisterScriptTexture(forScript, ptr);
        }

        #endregion

        #region Hooking Stuff
        public override bool MinHook_RegisterHook(string ofScript, uint address)
        {
            return MinHookManager.RegisterHook(ofScript, address);
        }
        #endregion

        #region Console
        public override void OpenConsole()
        {
            ConsoleUI.Open();
        }
        public override void CloseConsole()
        {
            ConsoleUI.Close();
        }
        public override void ClearConsole()
        {
            ConsoleUI.Clear();
        }

        public override bool IsConsoleOpen()
        {
            return ConsoleUI.IsConsoleOpen;
        }

        public override bool RegisterConsoleCommand(Guid fromScript, string name, Action<string[]> actionToExecute)
        {
            FoundScript fs = ScriptManager.GetFoundScript(fromScript);

            return fs != null && fs.AddConsoleCommand(name, actionToExecute);
        }
        public override bool ExecuteConsoleCommand(string name)
        {
            return ConsoleUI.ExecuteCommand(name);
        }

        public override string GetLastConsoleCommand()
        {
            return ConsoleUI.GetLastConsoleCommand();
        }
        public override void ResetLastConsoleCommand()
        {
            ConsoleUI.ResetLastConsoleCommand();
        }
        #endregion

        #region Phone
        public override bool RegisterPhoneNumber(Guid forScript, string number, Action dialedAction)
        {
            if (string.IsNullOrWhiteSpace(number) || dialedAction == null)
                return false;

            FoundScript fs = ScriptManager.GetFoundScript(forScript);
            return fs != null && fs.AddPhoneNumber(number, dialedAction);
        }
        public override bool UnregisterPhoneNumber(Guid fromScript, string number)
        {
            if (string.IsNullOrWhiteSpace(number))
                return false;

            FoundScript fs = ScriptManager.GetFoundScript(fromScript);
            return fs != null && fs.RemovePhoneNumber(number);
        }
        #endregion

        #region Game
        public override bool IsGameInFocus()
        {
            return IsGTAIVWindowInFocus;
        }
        public override void GetPlayerAndCurrentVehicleHandle(out int playerHandle, out int vehicleHandle)
        {
            playerHandle = PlayerPedHandle;
            vehicleHandle = PlayerVehicleHandle;
        }
        #endregion

        #region Thread

        public override void WaitInScript(Guid id, int milliseconds)
        {
            if (id != Guid.Empty)
            {
                // Try to wait in the target script
                FoundScript fs = ScriptManager.GetFoundScript(id);

                if (fs != null)
                {
                    Helper.WriteToDebugOutput(Priority.Default, "Script '{0}' wants to wait for {1}ms.", fs.GetEntryPointName(), milliseconds);
                    fs.Wait(milliseconds);
                }
            }
            else
            {
                // Try to wait in the current thread if no target script id was provided
                ThreadManager.WaitInThread(GetCurrentThreadID(), milliseconds);
            }
        }
        public override object GetScriptThisThreadIsOwnedBy()
        {
            if (ThreadManager.TryGetThread(GetCurrentThreadID(), out NetThread thread))
            {
                FoundScript fs = (thread as ScriptThread)?.OwnerScript;

                if (fs != null && fs.IsReady())
                    return fs.GetTheScriptObject();
            }

            return null;
        }

        // Dispatches the native call to the main thread to be invoked there
        // If the current thread is already the main thread, the native will get invoked directly
        public override void DispatchNativeCall(uint hash, UIntPtr contextPointer)
        {
            // Without the main thread's TLS context the native cannot be invoked from any thread
            if (!ThreadManager.IsMainThreadKnown())
            {
#if DEBUG
                Helper.BreakInDebugger();
#endif
                return;
            }

            // Check if native call can be invoked directly or if we need to do some trickery
            if (ThreadManager.IsCurrentThreadTheMainThread())
            {
                // Called from main thread, can be invoked directly
                IVNativeInvoke.Invoke(hash, contextPointer, ThreadManager.GetCurrentThreadID());
            }
            else
            {
                // Store the thread id this native function was called from before we change tls context
                int callerThreadId = ThreadManager.GetCurrentThreadID();

                // Invoke the native with tls context of main thread
                ThreadManager.SetCurrentThreadTlsContextToMainThreadContextAndExecute(() =>
                {
                    IVNativeInvoke.Invoke(hash, contextPointer, callerThreadId);
                });
            }
        }

        /// <returns>The managed ID of the game's main thread, or -1 while it is not known yet.</returns>
        public override int GetMainThreadID()
        {
            ThreadData data = ThreadManager.GetGameThreadData(GameThread.MainThread);
            return data == null ? -1 : data.ThreadID;
        }
        public override int GetCurrentThreadID()
        {
            return ThreadManager.GetCurrentThreadID();
        }
        public override bool IsThisThreadTheScriptRenderThread(int threadId)
        {
            return threadId == drawThread.ThreadId;
        }  

        public override void ThreadManager_StoreCurrentThreadTlsContext()
        {
            ThreadManager.StoreCurrentThreadTlsContext();
        }
        public override void ThreadManager_ChangeTlsContextOfCurrentThreadToContextOfTargetThread(int gameThreadId)
        {
            ThreadManager.ChangeTlsContextOfCurrentThreadToContextOfTargetThread((GameThread)gameThreadId);
        }
        public override void ThreadManager_RestoreTlsContextForCurrentThread()
        {
            ThreadManager.RestoreTlsContextForCurrentThread();
        }

        #endregion

        #region Native

        public override T CallNativeUsingManagedNativeCaller<T>(uint hash, NativeArg[] args)
        {
            return ManagedNativeCaller.Call<T>(hash, args);
        }

        /// <returns>The hash, or 0 when the name is unknown (the wrapper's abstract method has no out parameter).</returns>
        public override uint TryGetNativeHashByName(string name)
        {
            return ManagedNativeCaller.TryGetNativeHashFromString(name, out uint hash) ? hash : 0U;
        }

        #endregion

        #region Tasks
        public override void WaitInTask(Guid id, int waitTimeInMilliseconds)
        {
            TaskManager.Wait(id, waitTimeInMilliseconds);
        }
        public override void AbortTaskOrTimer(Guid id)
        {
            TaskManager.RequestCancellation(id);
        }
        public override void ChangeTimerState(Guid id, bool pause)
        {
            TaskManager.SetTimerPaused(id, pause);
        }
        public override void ChangeTimerInterval(Guid id, int interval)
        {
            TaskManager.SetTimerInterval(id, interval);
        }
        #endregion

        #region Helper
        public override string Helper_ConvertObjectToJsonString(object obj, bool useFormatting)
        {
            if (obj == null)
                return string.Empty;

            // Find all fields which got the json exclude attribute
            IEnumerable<string> fieldsToIgnore = obj.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)
                .Where(x => x.GetCustomAttribute<ExcludeFromJsonSerializationAttribute>() != null)
                .Select(x => x.Name);

            // Like the deserializing sibling: a failure is logged and the script gets the 'no result' value
            try
            {
                return JsonConvert.SerializeObject(
                    obj,
                    useFormatting ? Formatting.Indented : Formatting.None,
                    new JsonSerializerSettings() { ContractResolver = new IgnorePropertiesResolver(fieldsToIgnore) });
            }
            catch (Exception ex)
            {
                Logger.LogWarningEx("Could not convert {0} to JSON. Details: {1}", obj.GetType().FullName, ex);
                return string.Empty;
            }
        }
        public override object Helper_ConvertJsonStringToObject(string str, Type targetType)
        {
            if (string.IsNullOrWhiteSpace(str))
                return null;

            try
            {
                return JsonConvert.DeserializeObject(str, targetType);
            }
            catch (Exception ex)
            {
                Logger.LogWarningEx("Could not convert JSON to {0}. Details: {1}", targetType, ex.Message);
                return null;
            }
        }
        #endregion

        #region ScriptHookDotNet
        // Result codes of SHDN_LateInitializeScript; the wrapper's abstract method returns int
        private const int LateInitializeOk = 0;
        private const int LateInitializeNullScript = 1;
        private const int LateInitializeScriptNotFound = 2;

        public override int SHDN_LateInitializeScript(string name, object script, out string assemblyFullPath)
        {
            if (!(script is GTA.Script gtaScript))
            {
                assemblyFullPath = null;
                return LateInitializeNullScript;
            }

            // The wrapper passes the type's full name; prefer the exact entry point, since a file can hold several scripts
            // and a file-name match could hand this instance to another script of the same file
            FoundScript fs = ScriptManager.GetSHDNScriptForLateInitialization(name);

            if (fs is SHDNFoundScript shdnScript)
            {
                Helper.WriteToDebugOutput(Priority.Default, "Found FoundScript object for late initialization of ScriptHookDotNet script {0}!", name);
                assemblyFullPath = fs.TheFileInfo.FullPath;
                shdnScript.LateInitialize(gtaScript);
                return LateInitializeOk;
            }
            else
            {
                Helper.WriteToDebugOutput(Priority.High, "Unable to find FoundScript object for late initialization of ScriptHookDotNet script {0}!", name);
            }

            assemblyFullPath = null;
            return LateInitializeScriptNotFound;
        }

        public override object SHDN_GetScriptByName(string name)
        {
            return ScriptManager.GetFoundScript(name)?.GetTheScriptObject();
        }
        public override object SHDN_GetScriptByGUID(Guid id)
        {
            return ScriptManager.GetFoundScript(id)?.GetTheScriptObject();
        }

        public override Guid SHDN_GetIdOfCurrentExecutingScript()
        {
            if (ThreadManager.TryGetThread(ThreadManager.GetCurrentThreadID(), out NetThread thread) && thread is ScriptThread scriptThread)
                return scriptThread.OwnerScript.ID;

            return Guid.Empty;
        }
        public override object SHDN_GetCurrentScript(int iEvent)
        {
            return SHDNManager.GetCurrentScript(iEvent);
        }
        public override void SHDN_SetCurrentScript(int iEvent, object script)
        {
            SHDNManager.SetCurrentScript(iEvent, script);
        }

        public override void SHDN_AddFont(object obj)
        {
            if (obj == null)
            {
                Logger.LogDebugEx("Given font object was null! Will not add to queue.");
                return;
            }

            SHDNManager.AddFont(obj);
            Logger.LogDebug("Successfully added new shdn font to queue!");
        }

        public override bool SHDN_VerboseLoggingEnabled()
        {
            return SHDNManager.EnableVerboseLogging;
        }
        public override bool SHDN_NativeCallLoggingEnabled()
        {
            return SHDNManager.NativeCallLoggingEnabled;
        }
        public override bool SHDN_IsScriptRunning(Guid id)
        {
            FoundScript fs = ScriptManager.GetFoundScript(id);
            return fs != null && fs.IsReady();
        }

        public override void SHDN_ShowMessage(string str, int time)
        {
            SHDNManager.SetMessageToShow(str);
            SHDNManager.SetMessageTime(time);
        }

        public override void SHDNCache_AddEntity(Guid ownerScript, object entity)
        {
            SHDNContentCacheManager.AddEntity(ownerScript, entity);
        }
        public override void SHDNCache_RemoveEntity(object entity)
        {
            SHDNContentCacheManager.RemoveEntity(entity);
        }
        public override void SHDNCache_RemoveEntity(int handle)
        {
            SHDNContentCacheManager.RemoveEntity(handle);
        }
        public override object SHDNCache_GetEntity(int handle, int requestedType, Guid ownerScript)
        {
            return SHDNContentCacheManager.GetEntity(handle, requestedType, ownerScript);
        }

        public override void SHDNCache_AddPlayer(object player)
        {
            SHDNContentCacheManager.AddPlayer(player);
        }
        public override void SHDNCache_RemovePlayer(object player)
        {
            SHDNContentCacheManager.RemovePlayer(player);
        }
        public override object SHDNCache_GetPlayer(int id)
        {
            return SHDNContentCacheManager.GetPlayer(id);
        }
        #endregion

        #endregion

    }
}