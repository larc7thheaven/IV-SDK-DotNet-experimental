using System;
using System.Net;
using System.Windows.Forms;

using IVSDKDotNet;
using IVSDKDotNet.Internal;
using IVSDKDotNet.Manager;
using IVSDKDotNet.Native;

using Manager.Classes;
using Manager.Classes.Downloads;
using Manager.Classes.Game;
using Manager.Classes.Remote;
using Manager.Classes.Scripts;
using Manager.Classes.Threading;
using Manager.Managers;
using Manager.NativeCalls;
using Manager.ScriptHookDotNet;
using Manager.UI.ImGuiHelpers;
using Manager.UI.Input;
using Manager.UI;
using Manager.UI.ConsoleCommands;
using Manager.UI.ManagerTabs;

namespace Manager
{
    public class Main : ManagerScript
    {

        #region Variables
        // Managers
        private readonly RemoteConnectionManager connectionManager;

        // Hooks
        private KeyWatchDog keyWatchDog;

        // Threading
        private GenericThread drawThread;

        // Rendering
        private readonly PopupQueue popups = new PopupQueue();

        // Other
        private readonly UpdateChecker updateChecker;
        private readonly SupportersDownload supporters = new SupportersDownload();
        private ImGuiIV_DrawingContext globalDrawCtx;

        private bool isShuttingDown;
        private bool wasLoadingMessageShown;
        private bool allowDrawing;
        private bool isFirstFrame = true;
        private readonly PerFrameErrorLog shdnProcessErrors = new PerFrameErrorLog();
        private bool wasFocusPauseLogged;
        private readonly PhoneNumberWatcher phoneNumberWatcher = new PhoneNumberWatcher(ScriptManager.RaiseBoundPhoneNumberAction);
        private readonly FrameEventHold frameEventHold = new FrameEventHold(PlayerPedHandle.Get, PlayerPedHandle.Exists);
        #endregion

        #region Constructor
        public Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += DependencyResolver.Resolve;

            // Before everything else: the plugins load right after this constructor and need the settings
            Config.ApplySettings(CLR.CLRBridge.Settings);

            // The update check and the supporters list. .NET may default to older protocols, which their hosts refuse.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            updateChecker = new UpdateChecker(CLR.CLRBridge.Version.ToString(), "https://www.dropbox.com/s/smaz6ij8dkzd7nh/version.txt?dl=1");
            connectionManager = new RemoteConnectionManager(new GameApiHost());

            // UI. The objects the commands use come before the commands.
            NotificationUI.Init();
            AboutTab.Init(updateChecker, supporters);
            DefaultCommands.Init(updateChecker, connectionManager);

            ConsoleCommandManager.Init(typeof(DefaultCommands), () => IVPlayerInfo.FindThePlayerPed() != UIntPtr.Zero);
            ConsoleUI.Init();

            UserNotices.NotificationRequested += NotificationUI.Show;
            UserNotices.PromptRequested += popups.Add;

            // Managers. Boot order (the creation and loading paths throw when it is broken):
            // - ThreadManager before the draw thread below and before any script thread is created.
            // - FileCacheManager before scripts or plugins are loaded (LoadScripts/LoadPlugins, called by the wrapper after this constructor).
            // - SHDNManager and SHDNContentCacheManager only in InitializationFinished, once the game settings exist.
            // Shutdown stops ThreadManager last, after every user of its threads.
            DelayedActionManager.Init();
            FileCacheManager.Init();
            PluginManager.Init();
            ScriptManager.Init();
            ThreadManager.Init();

            ManagedNativeCaller.Init();

            // Hooks
            keyWatchDog = new KeyWatchDog();
            keyWatchDog.KeyDown += KeyWatchDog_KeyDown;
            keyWatchDog.KeyUp += KeyWatchDog_KeyUp;

            // Threading
            drawThread = new GenericThread(() =>
            {
                ThreadManager.StoreCurrentThreadTlsContext();
                ThreadManager.ChangeTlsContextOfCurrentThreadToContextOfTargetThread(GameThread.RenderThread);

                // Always give the thread its own context back, also when drawing throws
                try
                {
                    if (!frameEventHold.ShouldHold())
                        ScriptManager.RaiseOnImGuiRendering(RAGE.GetDirect3DDevice9(), globalDrawCtx);
                }
                finally
                {
                    ThreadManager.RestoreTlsContextForCurrentThread();
                }
            });
            drawThread.BlockWait = true;
            ThreadManager.TryRegisterThread(drawThread, "IV-SDK .NET Draw Thread");
            drawThread.Launch();

            UpdateNotices.ShowResultsOf(updateChecker);

            GameState.Init();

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
            if (!Config.PauseScriptExecutionWhenNotInFocus || GameState.IsWindowInFocus)
                return false;

            return !IVNetwork.IsNetworkSession() && !IVNetwork.IsNetworkGameRunning();
        }

        public override void RaiseTick()
        {
            if (isShuttingDown)
                return;
            
            MainThreadQueues.ProcessActions();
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

            GameState.UpdatePlayer();

            // A failure here (e.g. a MissingMethodException from a wrong ScriptHookDotNet.dll, see
            // SHDNManager.CheckScriptHookDotNetBinding) must not skip the rest of this tick: plugins and scripts below.
            try
            {
                SHDNManager.Process(GameState.PlayerPedHandle, GameState.PlayerVehicleHandle, id => ScriptManager.GetFoundScript(id) != null);
            }
            catch (Exception ex)
            {
                shdnProcessErrors.Log("[Manager] ScriptHookDotNet processing failed, the other scripts keep running", ex);
            }

            AnniversaryEvents.Process(GameState.PlayerPedHandle);

            // Start constructing all scripts
            if (!wasLoadingMessageShown && !Natives.IS_SCREEN_FADED_OUT() && !ScriptManager.AreAllScriptsConstructed())
            {
                wasLoadingMessageShown = true;

                ScriptLoadingScreen.Show();
            }

            PluginManager.RaiseTick();

            ScriptManager.RaiseTick();

            // The scripts ticked: see if the per-frame events can go to them again
            frameEventHold.OnScriptsTicked();

            phoneNumberWatcher.Process();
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
            if (frameEventHold.ShouldHold())
                return;

            ScriptManager.RaiseDrawing();
        }
        public override void RaiseProcessCamera()
        {
            if (ArePausedBecauseUnfocused())
                return;
            if (frameEventHold.UpdateAndCheckHold())
                return;

            ScriptManager.RaiseProcessCamera();
        }
        public override void RaiseProcessAutomobile(UIntPtr vehPtr)
        {
            if (ArePausedBecauseUnfocused())
                return;
            if (frameEventHold.UpdateAndCheckHold())
                return;

            ScriptManager.RaiseProcessAutomobile(vehPtr);
        }
        public override void RaiseProcessPad(UIntPtr padPtr)
        {
            ThreadManager.StoreGameThreadData(GameThread.MainThread);

            connectionManager.Update();
            MainThreadQueues.ProcessScriptControl();

            if (ArePausedBecauseUnfocused())
                return;

            if (isFirstFrame)
            {
                if (Config.EnableAutomaticUpdateCheck)
                    updateChecker.CheckForUpdates(true);

                supporters.Start();
                isFirstFrame = false;
            }

            if (keyWatchDog != null)
                keyWatchDog.Process();

            if (!frameEventHold.UpdateAndCheckHold())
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

            PluginManager.RaiseOnImGuiGlobalRendering(devicePtr, ctx);

            // Allow the draw thread to tick which then allows every script do be able to draw stuff
            drawThread.TickNow();

            if (Config.UseCustomThemeForManagerAndConsole)
                UIStyles.SetImGuiPurpleStyle();

            popups.DoUI();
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
                ScriptLoader.ReloadIVSDKDotNetScripts();

            // ScriptHookDotNet scripts need to be reloaded
            ScriptLoader.ReloadSHDNScripts();

            ScriptManager.RaiseIngameStartup();
        }

        private void KeyWatchDog_KeyDown(object sender, KeyEventArgs e)
        {
            if (Config.PauseScriptExecutionWhenNotInFocus && !GameState.IsWindowInFocus)
                return;

            KeyChecker.CheckAll(e);

            if (Config.DisableKeyEvents)
                return;

            // KeyUp is not held back, so no key stays held in a script
            if (frameEventHold.UpdateAndCheckHold())
                return;

            ScriptManager.RaiseKeyDown(sender, e);
        }
        private void KeyWatchDog_KeyUp(object sender, KeyEventArgs e)
        {
            // Also without the focus: in a network game scripts go on after an Alt+Tab, and a key that was held then has to come up
            if (Config.DisableKeyEvents)
                return;

            ScriptManager.RaiseKeyUp(sender, e);
        }
        #endregion

        #region Overrides

        #region Manager Stuff
        public override void InitializationFinished(SettingsFile settings)
        {
            // Before the first script is loaded: it decides if ScriptHookDotNet scripts are
            SHDNManager.LoadIncludedScriptHookDotNetAssembly();

            // Start the API server (does nothing unless API.AllowConnections is set)
            connectionManager.Start(false);

            if (!Config.DisableScriptLoadOnStartup)
            {
                ScriptLoader.ReloadAllScripts();
            }

            allowDrawing = true;
        }
        public override void Shutdown()
        {
            // Tell all plugins that the manager is shutting down
            RunShutdownStep(PluginManager.RaiseOnShutdown);

            Logger.LogDebug("Manager is starting to shut down...");

            isShuttingDown = true;

            RunShutdownStep(connectionManager.Dispose);
            RunShutdownStep(() => ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true));
            RunShutdownStep(() => PluginManager.UnloadPlugins(AbortReason.Manager, false, forceUnload: true));
            RunShutdownStep(ConsoleCommandManager.Shutdown);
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
                UserNotices.PromptRequested -= popups.Add;
                popups.Clear();
            });
            RunShutdownStep(DelayedActionManager.Shutdown);
            // The resolver looks assemblies up in the file cache, which is gone after this
            AppDomain.CurrentDomain.AssemblyResolve -= DependencyResolver.Resolve;
            RunShutdownStep(FileCacheManager.Shutdown);
            RunShutdownStep(MinHookManager.Shutdown);
            RunShutdownStep(ScriptManager.Shutdown);
            RunShutdownStep(PluginManager.Shutdown);
            RunShutdownStep(SHDNContentCacheManager.Shutdown);
            RunShutdownStep(SHDNManager.Shutdown);
            RunShutdownStep(MainThreadQueues.Clear);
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
            ScriptLoader.ReloadAllScripts();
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

        /// <summary>The script that wants to do <paramref name="what"/>. Logs when it is not known, which is the case while its constructor runs.</summary>
        private static FoundScript GetCallingScript(Guid id, string what)
        {
            FoundScript script = ScriptManager.GetFoundScript(id);
            if (script == null)
                Logger.LogWarningEx("A script could not {0}: the script with the ID {1} is not active. A script can only do this from its Initialized event on, not in its constructor.", what, id);

            return script;
        }

        public override Guid StartNewTask(Guid forScript, Func<object> funcToExecute, Action<object> continueWithAction)
        {
            FoundScript s = GetCallingScript(forScript, "start a task");
            return s == null ? Guid.Empty : s.StartTask(funcToExecute, continueWithAction);
        }
        public override Guid StartNewTimer(Guid forScript, int interval, Action actionToExecute)
        {
            FoundScript s = GetCallingScript(forScript, "start a timer");
            return s == null ? Guid.Empty : s.StartTimer(interval, actionToExecute);
        }
        #endregion

        #region Plugin
        public override void LoadPlugins()
        {
            PluginManager.ReloadPlugins();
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
            ScriptTextures.Register(forScript, ptr);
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
            FoundScript fs = GetCallingScript(fromScript, "register a console command");

            return fs != null && fs.AddConsoleCommand(name, actionToExecute);
        }
        public override bool ExecuteConsoleCommand(string input)
        {
            return ConsoleCommandManager.Execute(input);
        }

        public override string GetLastConsoleCommand()
        {
            return ConsoleCommandManager.LastCommand;
        }
        public override void ResetLastConsoleCommand()
        {
            ConsoleCommandManager.ResetLastCommand();
        }
        #endregion

        #region Phone
        public override bool RegisterPhoneNumber(Guid forScript, string number, Action dialedAction)
        {
            if (string.IsNullOrWhiteSpace(number) || dialedAction == null)
                return false;

            FoundScript fs = GetCallingScript(forScript, "register a phone number");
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
            return GameState.IsWindowInFocus;
        }
        public override void GetPlayerAndCurrentVehicleHandle(out int playerHandle, out int vehicleHandle)
        {
            playerHandle = GameState.PlayerPedHandle;
            vehicleHandle = GameState.PlayerVehicleHandle;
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

        /// <summary>
        /// Invokes the native on the calling thread with the TLS context of the main thread, which natives need. Before the main
        /// thread is known the native is not invoked at all: its result stays 0, and ThreadManager logs that once.
        /// </summary>
        public override void DispatchNativeCall(uint hash, UIntPtr contextPointer)
        {
            int callerThreadId = ThreadManager.GetCurrentThreadID();
            ThreadManager.TryRunWithMainThreadContext(() => IVNativeInvoke.Invoke(hash, contextPointer, callerThreadId));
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
            return threadId == drawThread.ThreadID;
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
            return ScriptJson.Serialize(obj, useFormatting);
        }
        public override object Helper_ConvertJsonStringToObject(string str, Type targetType)
        {
            return ScriptJson.Deserialize(str, targetType);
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
            SHDNManager.AddFont(obj);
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