using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

using Newtonsoft.Json;

using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Internal;
using IVSDKDotNet.Manager;
using IVSDKDotNet.Native;

using Manager.Classes;
using Manager.Classes.Scripts;
using Manager.Classes.Threading;
using Manager.Managers;
using Manager.UI;
using Manager.Classes.Tasks;

namespace Manager
{
    public class Main : ManagerScript
    {

        #region Variables
        internal static Main Instance;

        // Lists
        private ConcurrentQueue<ImPopup> pendingPopups; // added from any thread, shown on the render thread

        public List<string> TierOneSupporters { get; private set; }
        public List<string> TierTwoSupporters { get; private set; }
        public List<string> TierThreeSupporters { get; private set; }


        // Managers
        public RemoteConnectionManager ConnectionManager { get; private set; }

        // Hooks
        private KeyWatchDog keyWatchDog;

        // Threading
        private GenericThread drawThread;

        // Rendering
        private ImPopup currentPopup;

        // Other
        public UpdateChecker UpdateChecker { get; private set; }
        private WebClient downloadClient;
        public Process GTAIVProcess { get; private set; }
        private ImGuiIV_DrawingContext globalDrawCtx;

        private bool isShuttingDown;
        private bool wasLoadingMessageShown;
        private bool allowDrawing;
        public bool FirstFrame { get; private set; } = true;
        public bool IsGTAIVWindowInFocus { get; private set; }
        public bool OnWindowFocusChangedEventCalled { get; private set; }
        private bool wasBoundPhoneNumbersProcessed;

        // Updated every frame by the main thread tick; fields because the natives write them through out parameters
        private int playerPedHandle;
        private int playerVehicleHandle;
        public int PlayerPedHandle => playerPedHandle;
        public int PlayerVehicleHandle => playerVehicleHandle;

        // Per-frame script events are held back from IngameStartup (a save is about to load, a new game starts, the
        // episode changes) until the player exists again and the scripts have ticked a few times. While the game
        // rebuilds the world, ProcessCamera/ProcessAutomobile/ProcessPad/Drawing/ImGui drawing/KeyDown keep firing, but the player ped and
        // vehicles a script cached in its Tick are already deleted: a native given one of their handles reads freed
        // memory and crashes the game (LibertyTweaks' ShakeWhenBulletsAreNear did exactly that in ProcessCamera).
        private const int FrameEventHoldTicksAfterPlayer = 2;
        private const double FrameEventHoldMaxSeconds = 60d;
        //
        // The same happens without any load when the game replaces the player ped (respawn after death or arrest, a model
        // or outfit change, some missions): until a script's next Tick, the handle it cached belongs to a ped that no longer
        // exists. So the per-frame events also compare the player ped's pool handle (it includes the slot's generation, so
        // a new ped in the same slot counts as a change) with the one the scripts last ticked with, and hold back the
        // events the same way when it differs.
        private volatile bool holdFrameEvents;
        private int frameEventHoldTicksWithPlayer;
        private DateTime frameEventHoldStartedAt;
        private volatile uint playerPedHandleAtLastTick;
        private volatile bool playerPedHandleAtLastTickKnown;
        private int playerChangeHoldsLogged;
        private bool logFrameEventHoldEnd; // only when its start was logged too
        private static volatile IVPool cachedPedPool;

#if PREVIEW
        private SettingsFile previewDatFile;
#endif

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
            NotificationUI.ShowNotification(NotificationType.Error, DateTime.UtcNow.AddSeconds(5), "An error occured while checking for IV-SDK .NET updates", "Check the IV-SDK .NET console for more details.", "UPDATE_CHECK_FAILED");
            Logger.LogErrorEx("Error while checking for updates. Details: {0}", e.ToString());
        }
        private void UpdateChecker_VersionCheckCompleted(UpdateChecker.VersionCheckInfo result)
        {
            if (result.NewVersionAvailable)
            {
                NotificationUI.ShowNotification(NotificationType.Default, DateTime.UtcNow.AddSeconds(7), "New IV-SDK .NET update available!", string.Format("Version {0} of IV-SDK .NET is available to download.", result.NewVersion), "NEW_UPDATE_AVAILABLE");
                Logger.LogEx("Version {0} of IV-SDK .NET is available!", result.NewVersion);
            }
            else
            {
                Logger.Log("There is currently no new IV-SDK .NET update available.");

                if (!result.IsSilentCheck)
                    NotificationUI.ShowNotification(NotificationType.Default, DateTime.UtcNow.AddSeconds(7), "No new IV-SDK .NET update available", "There is currently no new IV-SDK .NET update available.", "NO_NEW_UPDATE_AVAILABLE");
            }
        }

        // DownloadClient
        /// <summary>Reads a downloaded supporters list (a JSON string array). Keeps <paramref name="current"/> when the data is empty, "null" or malformed.</summary>
        private static List<string> ParseSupporters(string data, string tierName, List<string> current)
        {
            if (string.IsNullOrWhiteSpace(data))
                return current;

            try
            {
                return JsonConvert.DeserializeObject<List<string>>(data) ?? current;
            }
            catch (JsonException ex)
            {
                Logger.LogWarningEx("Could not read the {0} supporters list: {1}", tierName, ex.Message);
                return current;
            }
        }
        private void DownloadClient_DownloadStringCompleted(object sender, DownloadStringCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                Logger.LogErrorEx("An error occured while trying to gather some basic information!{0}" +
                    "The thing that failed: {1}{0}" +
                    "Details: {2}", Environment.NewLine, e.UserState == null ? "UNKNOWN" : e.UserState, e.Error);
                return;
            }

            // A bad list is logged and skipped by ParseSupporters, so the download chain still continues to the next tier
            try
            {
                switch (e.UserState.ToString())
                {
                    case "GET_TIER_ONE_SUPPORTERS":
                        {
                            TierOneSupporters = ParseSupporters(e.Result, "tier one", TierOneSupporters);

                            downloadClient.DownloadStringAsync(new Uri("https://www.dropbox.com/scl/fi/lvt1vd1uvkn7noalsw483/TierTwoSupporter.json?rlkey=7kdoynmiep0nilnyqqbib4s1e&dl=1"), "GET_TIER_TWO_SUPPORTERS");
                        }
                        break;
                    case "GET_TIER_TWO_SUPPORTERS":
                        {
                            TierTwoSupporters = ParseSupporters(e.Result, "tier two", TierTwoSupporters);

                            downloadClient.DownloadStringAsync(new Uri("https://www.dropbox.com/scl/fi/6ey0rb7uib8bxd8t0suy3/TierThreeSupporter.json?rlkey=33svhsggspdvbwdnpcnx684j4&dl=1"), "GET_TIER_THREE_SUPPORTERS");
                        }
                        break;
                    case "GET_TIER_THREE_SUPPORTERS":
                        {
                            TierThreeSupporters = ParseSupporters(e.Result, "tier three", TierThreeSupporters);

                            Logger.LogDebug("Got all supporters!");
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("An error occured while trying to process basic information!{0}" +
                    "Details: {1}", Environment.NewLine, ex);
            }
        }

        #endregion

        #region Constructor
        public Main()
        {
            Instance = this;

            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;

            // Lists
            pendingPopups =                 new ConcurrentQueue<ImPopup>();
            TierOneSupporters =             new List<string>();
            TierTwoSupporters =             new List<string>();
            TierThreeSupporters =           new List<string>();

            // UI
            NotificationUI.Init();

            ConsoleUI.Init();
            ConsoleUI.OnConsoleCommand += Console_OnConsoleCommand;

            UserNotices.NotificationRequested += ShowUserNotice;
            UserNotices.PromptRequested += ShowUserPrompt;

            // Managers. Boot order (the creation and loading paths throw when it is broken):
            // - ThreadManager before the draw thread below and before any script thread is created.
            // - FileCacheManager before scripts or plugins are loaded (LoadScripts/LoadPlugins, called by the wrapper after this constructor).
            // - SHDNManager and SHDNContentCacheManager only in InitializationFinished, once the game settings exist.
            // Shutdown stops ThreadManager last, after every user of its threads.
            DelayedActionManager.Init();
            FileCacheManager.Init();
            PluginManager.Init();
            ConnectionManager = new RemoteConnectionManager();
            ScriptManager.Init();
            ThreadManager.Init();

            ManagedNativeCaller.Init();

            // Hooks
            keyWatchDog = new KeyWatchDog();
            keyWatchDog.KeyDown += KeyWatchDog_KeyDown;
            keyWatchDog.KeyUp += KeyWatchDog_KeyUp;

            // Methods of the wrapper the manager only finds via reflection. Before any script or plugin gets loaded
            if (Reflection.Init())
                Logger.LogDebug("Initialized Reflection class.");
            else
                Logger.LogDebug("Failed to initialize Reflection class!");

            // Threading
            drawThread = ThreadManager.CreateGenericThread(() =>
            {
                ThreadManager.StoreCurrentThreadTlsContext();
                ThreadManager.ChangeTlsContextOfCurrentThreadToContextOfTargetThread(GameThread.RenderThread);

                // Always give the thread its own context back, also when drawing throws
                try
                {
                    // Not while a save loads or right after the player ped changed (see holdFrameEvents)
                    if (!holdFrameEvents && !IsPlayerPedChangedSinceLastTick(out _))
                        ScriptManager.RaiseOnD3D9Frame(RAGE.GetDirect3DDevice9(), globalDrawCtx);
                }
                finally
                {
                    ThreadManager.RestoreTlsContextForCurrentThread();
                }

            }, threadName: "IV-SDK .NET Draw Thread");
            drawThread.BlockWait = true;
            drawThread.Launch();

            // Other
            UpdateChecker = new UpdateChecker(CLR.CLRBridge.Version.ToString(), "https://www.dropbox.com/s/smaz6ij8dkzd7nh/version.txt?dl=1");
            UpdateChecker.VersionCheckFailed +=     UpdateChecker_VersionCheckFailed;
            UpdateChecker.VersionCheckCompleted +=  UpdateChecker_VersionCheckCompleted;

            downloadClient = new WebClient();
            downloadClient.DownloadStringCompleted += DownloadClient_DownloadStringCompleted;

            GTAIVProcess = Process.GetCurrentProcess();

            // Scripts and hotkeys pause while the window is not in focus, so this also is how long they stay paused after it got the focus back
            TaskManager.StartManagerTimer(250, () =>
            {

                IsGTAIVWindowInFocus = ProcessHelper.IsProcessInFocus(GTAIVProcess);

                if (IsGTAIVWindowInFocus)
                {
                    if (!OnWindowFocusChangedEventCalled)
                    {
                        Reflection.LocalRAGE.RaiseOnWindowFocusChanged(true);
                        OnWindowFocusChangedEventCalled = true;
                    }
                }
                else
                {
                    if (OnWindowFocusChangedEventCalled)
                    {
                        Reflection.LocalRAGE.RaiseOnWindowFocusChanged(false);
                        OnWindowFocusChangedEventCalled = false;
                    }
                }

            });

            AnniversaryEvents.Init();

            CheckFirstStart();

#if PREVIEW
            CheckPreviewBuild();
#endif
        }
        #endregion

        private int shdnProcessErrorCount;
        private bool wasFocusPauseLogged;

        // How long the loading screen waits for all scripts to construct before the game continues anyway
        private const int ScriptConstructionTimeoutSeconds = 120;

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
            // The label has room only for its original text (about 10 characters), so use the longest message that fits.
            string originalText = IVText.TheIVText.Get(0x5B52D1DE, string.Empty);
            int labelRoom = originalText == null ? 0 : originalText.Length;
            string shownLoadingText = null;
            void ShowLoadingText(params string[] candidates)
            {
                string text = FirstThatFits(labelRoom, candidates);
                if (text == null || text == shownLoadingText)
                    return;

                shownLoadingText = text;
                IVText.TheIVText.ReplaceTextOfTextLabel(0x5B52D1DE, text);
            }

            try
            {
                ShowLoadingText("Waiting for scripts to finish constructing...", "Starting scripts...", "Scripts...", "Wait...");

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
                    ShowLoadingText(
                        string.Format("Constructing script {0} out of {1}...", constructedScripts, scriptsToConstruct),
                        string.Format("Script {0}/{1}", constructedScripts, scriptsToConstruct),
                        string.Format("{0}/{1}", constructedScripts, scriptsToConstruct));

                    ThreadManager.ForceAllScriptThreadsToTick(); // Keep them threads tickin'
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
            // SHDNManager.ReportScriptHookDotNetBinding) must not skip the rest of this tick: plugins and scripts below.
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
            UpdateFrameEventHold();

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
            // Render thread: only read the state, a hold is started by the main thread's events
            if (holdFrameEvents || IsPlayerPedChangedSinceLastTick(out _))
                return;

            ScriptManager.RaiseDrawing();
        }
        public override void RaiseProcessCamera()
        {
            if (ArePausedBecauseUnfocused())
                return;
            if (ShouldHoldFrameEvents())
                return;

            ScriptManager.RaiseProcessCamera();
        }
        public override void RaiseProcessAutomobile(UIntPtr vehPtr)
        {
            if (ArePausedBecauseUnfocused())
                return;
            if (ShouldHoldFrameEvents())
                return;

            ScriptManager.RaiseProcessAutomobile(vehPtr);
        }
        public override void RaiseProcessPad(UIntPtr padPtr)
        {
            ThreadManager.StoreGameThreadData(GameThread.MainThread);

            ConnectionManager.Update();

            if (ArePausedBecauseUnfocused())
                return;

            if (FirstFrame)
            {
                if (Config.EnableAutomaticUpdateCheck)
                    UpdateChecker.CheckForUpdates(true);

                StartSupportersDownload();
                FirstFrame = false;
            }

            if (keyWatchDog != null)
                keyWatchDog.Process();

            // Not while a save loads or right after the player ped changed (see holdFrameEvents)
            if (!ShouldHoldFrameEvents())
                ScriptManager.RaiseProcessPad(padPtr);
        }
        /// <summary>
        /// Starts holding back the per-frame script events (see <see cref="holdFrameEvents"/>).
        /// </summary>
        private void BeginFrameEventHold()
        {
            frameEventHoldTicksWithPlayer = 0;
            frameEventHoldStartedAt = DateTime.UtcNow;
            holdFrameEvents = true;
            logFrameEventHoldEnd = true;

            Logger.Log("[Manager] A save is loading (or a new game / episode starts): ProcessCamera, ProcessAutomobile, ProcessPad, Drawing, OnImGuiRendering and KeyDown are held back from scripts until the player exists again.");
        }
        /// <summary>
        /// The first candidate that is at most <paramref name="room"/> characters long, or null when none fits.
        /// </summary>
        private static string FirstThatFits(int room, string[] candidates)
        {
            foreach (string candidate in candidates)
            {
                if (candidate != null && candidate.Length <= room)
                    return candidate;
            }
            return null;
        }
        /// <summary>
        /// The pool handle of the player ped right now, or 0 when there is none.
        /// </summary>
        private static uint GetCurrentPlayerPedHandle()
        {
            UIntPtr ped = IVPlayerInfo.FindThePlayerPed();
            if (ped == UIntPtr.Zero)
                return 0;

            // Called by every ProcessAutomobile (thousands of times a second): GetPedPool allocates a new wrapper each
            // call, so keep one. The game creates its ped pool once and never replaces it.
            IVPool pool = cachedPedPool;
            if (pool == null)
                cachedPedPool = pool = IVPools.GetPedPool();

            return pool == null ? 0 : pool.GetIndex(ped);
        }
        /// <summary>
        /// True when the player ped is not the one the scripts saw in their last Tick. Only reads: safe from any thread.
        /// </summary>
        private bool IsPlayerPedChangedSinceLastTick(out uint current)
        {
            current = 0;
            if (!playerPedHandleAtLastTickKnown)
                return false;

            current = GetCurrentPlayerPedHandle();
            uint last = playerPedHandleAtLastTick;
            if (current == last)
                return false;

            // A script that follows several players (split screen, co-op) switches the player in focus, also in the middle of a
            // frame. Then the previous ped still exists and every handle the scripts cached stays valid: nothing to hold back.
            return current == 0 || last == 0 || cachedPedPool == null || cachedPedPool.GetAt(last) == UIntPtr.Zero;
        }
        /// <summary>
        /// For the per-frame events of the game's main thread. True when they must be held back: a hold is running, or the
        /// player ped changed since the scripts' last Tick (then a hold starts, ended by <see cref="UpdateFrameEventHold"/>).
        /// </summary>
        private bool ShouldHoldFrameEvents()
        {
            if (holdFrameEvents)
                return true;
            if (!IsPlayerPedChangedSinceLastTick(out uint current))
                return false;

            frameEventHoldTicksWithPlayer = 0;
            frameEventHoldStartedAt = DateTime.UtcNow;
            holdFrameEvents = true;

            // Respawns happen a lot in a session: log the first ones, then only every 50th
            playerChangeHoldsLogged++;
            logFrameEventHoldEnd = playerChangeHoldsLogged <= 10 || (playerChangeHoldsLogged % 50) == 0;
            if (logFrameEventHoldEnd)
                Logger.Log(string.Format("[Manager] The player ped changed (handle 0x{0:X8} -> 0x{1:X8}, e.g. a respawn or model change; #{2}): per-frame script events are held until the scripts ticked with the new one.",
                    playerPedHandleAtLastTick, current, playerChangeHoldsLogged));

            return true;
        }
        /// <summary>
        /// Called after every script Tick: ends the hold once the player has existed for a few ticks, so scripts have
        /// refreshed what they cached in their Tick before any per-frame event reaches them again.
        /// </summary>
        private void UpdateFrameEventHold()
        {
            // The handle the scripts just ticked with (see IsPlayerPedChangedSinceLastTick)
            playerPedHandleAtLastTick = GetCurrentPlayerPedHandle();
            playerPedHandleAtLastTickKnown = true;

            if (!holdFrameEvents)
                return;

            double heldSeconds = (DateTime.UtcNow - frameEventHoldStartedAt).TotalSeconds;

            if (IVPlayerInfo.FindThePlayerPed() != UIntPtr.Zero)
                frameEventHoldTicksWithPlayer++;
            else
                frameEventHoldTicksWithPlayer = 0;

            if (frameEventHoldTicksWithPlayer >= FrameEventHoldTicksAfterPlayer)
            {
                holdFrameEvents = false;
                if (logFrameEventHoldEnd)
                    Logger.Log(string.Format("[Manager] The player exists and scripts ticked {0} times with it: per-frame script events resume ({1:0.0} s after the hold began).", frameEventHoldTicksWithPlayer, heldSeconds));
            }
            else if (heldSeconds > FrameEventHoldMaxSeconds)
            {
                holdFrameEvents = false;
                Logger.LogWarning(string.Format("[Manager] Per-frame script events resume after {0:0} s although the player was not found: the hold does not last longer than that.", heldSeconds));
            }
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
            UIStyles.ResetImGuiStyle();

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
            ManagerUI.DoUI(devicePtr, ctx);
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

            BeginFrameEventHold();

            if (Config.ReloadScriptsOnReload)
                ScriptManager.LoadIVSDKDotNetScripts();

            // ScriptHookDotNet scripts need to be reloaded
            ScriptManager.LoadSHDNScripts();

            ScriptManager.RaiseIngameStartup();
        }

        private void KeyWatchDog_KeyDown(object sender, KeyEventArgs e)
        {
            if (Config.PauseScriptExecutionWhenNotInFocus && !IsGTAIVWindowInFocus)
                return;

            KeyChecker.CheckAll(e);

            if (Config.DisableKeyEvents)
                return;

            // Not while a save loads or right after the player ped changed (see holdFrameEvents). KeyUp still goes
            // through, so no key stays held in a script.
            if (ShouldHoldFrameEvents())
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

#region Methods

#if PREVIEW
        private void CheckPreviewBuild()
        {
            string previewDatFilePath = Path.Combine(CLR.CLRBridge.IVSDKDotNetDataPath, "preview.dat");
            previewDatFile = new SettingsFile(previewDatFilePath);

            bool canShowDialog = false;

            if (previewDatFile.Load())
            {
                if (!previewDatFile.DoesSectionExists("Preview"))
                {
                    previewDatFile.Clear();
                    previewDatFile.AddSection("Preview");
                    previewDatFile.AddKeyToSection("Preview", "Version");
                }

                // Check if dialog was already shown for current preview version
                canShowDialog = previewDatFile.GetValue("Preview", "Version", "0") != CLR.CLRBridge.Version.ToString();
            }
            else // File does not exists
            {
                try
                {
                    File.Create(previewDatFilePath).Dispose();
                    previewDatFile.AddSection("Preview");
                    previewDatFile.AddKeyToSection("Preview", "Version");
                    canShowDialog = true;
                }
                catch (Exception ex)
                {
                    // Only means the preview notice is not shown
                    Logger.LogWarningEx("Could not create {0}. Details: {1}", previewDatFilePath, ex.Message);
                }
            }

            if (canShowDialog)
            {
                AddPendingPopup(new ImPopup(
                    "IV-SDK .NET Preview Version",
                    string.Format("This is a preview version of IV-SDK .NET v{1}, which means it's only meant to be a preview of what to expect in the final update.{0}" +
                    "You usually only get this preview when you got an active Patreon/Ko-fi subscription. So if that's the case, thank you!{0}" +
                    "If you got this preview build from somewhere else, maybe consider supporting my work and get access to more preview stuff!{0}{0}" +
                    "If you encounter any bugs or got any suggestions, be sure to share them on my discord server or on the gtaforums IV-SDK .NET thread!", Environment.NewLine, CLR.CLRBridge.Version),
                    true,
                    "Understood",
                    null,
                    () =>
                    {
                        // Save that dialog was shown for current preview version
                        previewDatFile.SetValue("Preview", "Version", CLR.CLRBridge.Version.ToString());
                        previewDatFile.Save();

                        previewDatFile.Clear();
                        previewDatFile = null;
                    },
                    null));
            }
        }
#endif
        private void CheckFirstStart()
        {
            string path = Path.Combine(CLR.CLRBridge.IVSDKDotNetDataPath, "noFirstStart.dat");
            
            if (!File.Exists(path))
            {
                try
                {
                    File.Create(path).Dispose();
                }
                catch (Exception){}

                AddPendingPopup(new ImPopup(
                    "Welcome to IV-SDK .NET!",
                    "It looks like this is your first time using IV-SDK .NET. " +
                    "To get started, check out the official documentation to learn everything about IV-SDK .NET.",
                    true,
                    "Understood",
                    "View Documentation",
                    null,
                    () =>
                    {
                        Process.Start("https://github.com/ClonkAndre/IV-SDK-DotNet/blob/main/Documentation/Home.md");
                    }));
            }
        }

        private void StartSupportersDownload()
        {
            try
            {
                downloadClient.DownloadStringAsync(new Uri("https://www.dropbox.com/scl/fi/ml4gx8sgzmznru5llcqpm/TierOneSupporter.json?rlkey=wldl4y6swfb2oy96h763grft3&dl=1"), "GET_TIER_ONE_SUPPORTERS");
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("An error occured while trying to get all current Patreon / Ko-fi supporters. Sorry about that :({0}" +
                    "Details: {1}", Environment.NewLine, ex);
            }
        }


        public void AddPendingPopup(ImPopup popup)
        {
            pendingPopups.Enqueue(popup);
        }

        // The managers raise UserNotices events instead of calling the UI; these show them
        private static void ShowUserNotice(UserNotice notice)
        {
            if (notice.Details == null)
                NotificationUI.ShowNotification(notice.Type, notice.ShowUntil, notice.Title, notice.Description, notice.Tag);
            else
                NotificationUI.ShowNotificationEx(notice.Type, notice.ShowUntil, new NotificationContent(notice.Title, notice.Description, notice.Details), notice.Tag);
        }
        private void ShowUserPrompt(UserPrompt prompt)
        {
            AddPendingPopup(prompt.Size == System.Numerics.Vector2.Zero
                ? new ImPopup(prompt.Title, prompt.Text, true, prompt.ConfirmText, prompt.AlternativeText, prompt.OnConfirm, prompt.OnAlternative)
                : new ImPopup(prompt.Title, prompt.Text, prompt.Size, true, prompt.ConfirmText, prompt.AlternativeText, prompt.OnConfirm, prompt.OnAlternative));
        }

#endregion

        #region Overrides

        #region Manager Stuff
        public override void InitializationFinished(SettingsFile settings)
        {
            Config.ApplySettings(settings);

            // Late initialize SHDN stuff
            SHDNManager.LoadIncludedScriptHookDotNetAssembly();
            if (!SHDNManager.ScriptHookDotNetHasExpectedMembers)
            {
                // Another ScriptHookDotNet (e.g. the standalone one) is in use and runs the ScriptHookDotNet scripts itself.
                // The scripts IV-SDK .NET already found must not be constructed a second time against it.
                ScriptManager.AbortScripts(ScriptType.ScriptHookDotNet, AbortReason.Manager);
                Logger.LogWarning("[Manager] IV-SDK .NET does not run ScriptHookDotNet scripts this session because another ScriptHookDotNet is in use. Set LoadScriptHookDotNetScripts=false in IVSDKDotNet\\config.ini to keep it that way without these messages.");
            }
            if (Config.LoadScriptHookDotNetScripts && !CLR.CLRBridge.DisableScriptHookDotNetLoading && SHDNManager.ScriptHookDotNetHasExpectedMembers)
            {
                SHDNManager.Init();
                SHDNContentCacheManager.Init();
            }

            // Start the API server (does nothing unless API.AllowConnections is set)
            ConnectionManager.Start(false);

            if (!Config.DisableScriptLoadOnStartup)
            {
                ScriptManager.LoadAllScripts();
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
            RunShutdownStep(() => ScriptManager.AbortScripts(null, AbortReason.Manager));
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
                UserNotices.NotificationRequested -= ShowUserNotice;
                UserNotices.PromptRequested -= ShowUserPrompt;
                while (pendingPopups.TryDequeue(out ImPopup _)) { }
                TierOneSupporters.Clear();
                TierTwoSupporters.Clear();
                TierThreeSupporters.Clear();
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
            ScriptManager.LoadAllScripts();
        }

        public override bool AbortScript(Guid id)
        {
            return ScriptManager.AbortScript(AbortReason.Script, id, true);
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

            if (script != null)
                return script.IsIVSDKDotNetScript;

            return false;
        }
	    public override bool IsIVSDKDotNetScript(string name)
        {
            FoundScript script = ScriptManager.GetFoundScript(name);

            if (script != null)
                return script.IsIVSDKDotNetScript;

            return false;
        }

        public override string GetScriptName(Guid id)
        {
            FoundScript foundScript = ScriptManager.GetFoundScript(id);

            return foundScript?.GetEntryPointName() ?? string.Empty;
        }
        public override string GetScriptFullPath(Guid id)
        {
            FoundScript foundScript = ScriptManager.GetFoundScript(id);

            if (foundScript != null)
                return foundScript.TheFileInfo.FullPath;

            return string.Empty;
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
            return s == null ? Guid.Empty : TaskManager.StartScriptTask(s, funcToExecute, continueWithAction);
        }
        public override Guid StartNewTimer(Guid forScript, int interval, Action actionToExecute)
        {
            FoundScript s = ScriptManager.GetFoundScript(forScript);
            return s == null ? Guid.Empty : TaskManager.StartScriptTimer(s, interval, actionToExecute);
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
            if (string.IsNullOrWhiteSpace(number))
                return false;
            if (dialedAction == null)
                return false;

            FoundScript fs = ScriptManager.GetFoundScript(forScript);

            if (fs != null)
                return fs.AddPhoneNumber(number, dialedAction);

            return false;
        }
        public override bool UnregisterPhoneNumber(Guid fromScript, string number)
        {
            if (string.IsNullOrWhiteSpace(number))
                return false;

            FoundScript fs = ScriptManager.GetFoundScript(fromScript);

            if (fs != null)
                return fs.RemovePhoneNumber(number);

            return false;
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
                if (thread.Type == ThreadType.ScriptThread)
                {
                    FoundScript fs = (thread as ScriptThread).OwnerScript;

                    if (!fs.IsReady())
                        return null;

                    return fs.GetTheScriptObject();
                }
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
            if (ManagedNativeCaller.TryGetNativeHashFromString(name, out uint hash))
                return hash;

            return 0U;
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
                    new JsonSerializerSettings() { ContractResolver = new JsonHelper.IgnorePropertiesResolver(fieldsToIgnore) });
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
            if (script == null)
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
                shdnScript.LateInitialize(script);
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
            FoundScript fs = ScriptManager.GetFoundScript(name);

            if (fs != null)
                return fs.GetTheScriptObject();

            return null;
        }
        public override object SHDN_GetScriptByGUID(Guid id)
        {
            FoundScript fs = ScriptManager.GetFoundScript(id);

            if (fs != null)
                return fs.GetTheScriptObject();

            return null;
        }

        public override Guid SHDN_GetIdOfCurrentExecutingScript()
        {
            if (ThreadManager.TryGetThread(ThreadManager.GetCurrentThreadID(), out NetThread thread))
            {
                // This was called from within a script so it should be a script thread
                if (thread.Type != ThreadType.ScriptThread)
                    return Guid.Empty;

                return (thread as ScriptThread).OwnerScript.ID;
            }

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

            if (fs != null)
                return fs.IsReady();

            return false;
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