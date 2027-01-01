using System;
using System.Net;
using System.Windows.Forms;

using IVSDKDotNet;
using IVSDKDotNet.Internal;
using IVSDKDotNet.Manager;
using IVSDKDotNet.Native;

using Manager.Common;
using Manager.Configuration;
using Manager.ConsoleCommands;
using Manager.Downloads;
using Manager.Files;
using Manager.Game;
using Manager.NativeCalls;
using Manager.Plugins;
using Manager.Remote;
using Manager.ScriptHookDotNet;
using Manager.Scripts;
using Manager.Tasks;
using Manager.Threading;
using Manager.UI;
using Manager.UI.ConsoleCommands;
using Manager.UI.ImGuiHelpers;
using Manager.UI.Input;
using Manager.UI.ManagerTabs;

namespace Manager
{
    /// <summary>
    /// The Manager itself: starts and stops its parts and hands the events of the game to them. What it does for scripts, plugins and
    /// ScriptHookDotNet is in Main.ScriptApi.cs.
    /// </summary>
    public partial class Main : ManagerScript
    {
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
        private readonly PhoneNumberWatcher phoneNumberWatcher = new PhoneNumberWatcher(ScriptManager.RaiseBoundPhoneNumberAction);
        private readonly FrameEventHold frameEventHold = new FrameEventHold(PlayerPedHandle.Get, PlayerPedHandle.Exists);
        private readonly ScriptEventGate eventGate;

        public Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += DependencyResolver.Resolve;

            // Before everything else: the plugins load right after this constructor and need the settings
            Config.ApplySettings(CLR.CLRBridge.Settings);

            // The update check and the supporters list. .NET may default to older protocols, which their hosts refuse.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            updateChecker = new UpdateChecker(CLR.CLRBridge.Version.ToString(), "https://www.dropbox.com/s/smaz6ij8dkzd7nh/version.txt?dl=1");
            connectionManager = new RemoteConnectionManager(new GameApiHost());

            eventGate = new ScriptEventGate(IsPausedWithoutFocus, () => IVNetwork.IsNetworkSession() || IVNetwork.IsNetworkGameRunning(), frameEventHold);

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
            drawThread = new GenericThread(() => ThreadManager.RunWithRenderThreadContext(() =>
            {
                if (eventGate.AllowsImGuiRendering())
                    ScriptManager.RaiseOnImGuiRendering(RAGE.GetDirect3DDevice9(), globalDrawCtx);
            }));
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

        #region Raisers
        private static bool IsPausedWithoutFocus()
        {
            return Config.PauseScriptExecutionWhenNotInFocus && !GameState.IsWindowInFocus;
        }

        public override void RaiseTick()
        {
            if (isShuttingDown)
                return;
            
            MainThreadQueues.ProcessActions();
            ThreadManager.ProcessMainThread();

            if (!eventGate.AllowsTick())
                return;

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
            if (eventGate.AllowsDrawing())
                ScriptManager.RaiseDrawing();
        }
        public override void RaiseProcessCamera()
        {
            if (eventGate.AllowsFrameEvent())
                ScriptManager.RaiseProcessCamera();
        }
        public override void RaiseProcessAutomobile(UIntPtr vehPtr)
        {
            if (eventGate.AllowsFrameEvent())
                ScriptManager.RaiseProcessAutomobile(vehPtr);
        }
        public override void RaiseProcessPad(UIntPtr padPtr)
        {
            ThreadManager.StoreGameThreadData(GameThread.MainThread);

            connectionManager.Update();
            MainThreadQueues.ProcessScriptControl();

            if (eventGate.IsPaused())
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

            if (eventGate.AllowsFrameEvent())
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
            if (IsPausedWithoutFocus())
                return;

            KeyChecker.CheckAll(e);

            if (Config.DisableKeyEvents)
                return;

            if (eventGate.AllowsKeyDown())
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
            GuardedSteps.RunAll("shutting down the Manager",
                PluginManager.RaiseOnShutdown, // while everything still works
                () =>
                {
                    Logger.LogDebug("Manager is starting to shut down...");
                    isShuttingDown = true;
                },
                connectionManager.Dispose,
                () => ScriptManager.AbortScripts(null, AbortReason.Manager, forceAbort: true),
                () => PluginManager.UnloadPlugins(AbortReason.Manager, false, forceUnload: true),
                ConsoleCommandManager.Shutdown,
                ConsoleUI.Shutdown,
                NotificationUI.Shutdown,
                () =>
                {
                    keyWatchDog?.Dispose();
                    keyWatchDog = null;
                },
                () => TaskManager.StopAll(TimeSpan.FromSeconds(3.5d)),
                () =>
                {
                    UserNotices.NotificationRequested -= NotificationUI.Show;
                    UserNotices.PromptRequested -= popups.Add;
                    popups.Clear();
                },
                DelayedActionManager.Shutdown,
                // The resolver looks assemblies up in the file cache, which is gone after this
                () => AppDomain.CurrentDomain.AssemblyResolve -= DependencyResolver.Resolve,
                FileCacheManager.Shutdown,
                MinHookManager.Shutdown,
                ScriptManager.Shutdown,
                PluginManager.Shutdown,
                SHDNContentCacheManager.Shutdown,
                SHDNManager.Shutdown,
                MainThreadQueues.Clear,
                ThreadManager.Shutdown);

            Logger.LogDebug("Manager finished its shutting down process!");
        }
        #endregion

        #endregion
    }
}