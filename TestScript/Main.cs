using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using System.Threading;
using System.Windows.Forms;

using CCL.GTAIV;
using CCL.GTAIV.Extensions;

using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Hooking;
using static IVSDKDotNet.Native.Natives;

namespace TestScript
{
    public partial class Main : Script
    {
        internal static Main Instance;

        public static DelayedCalling TheDelayedCaller;

        public ConcurrentQueue<Action> MainThreadQueue = new ConcurrentQueue<Action>();

        #region Variables
        public Vector3 PlayerPos;

        [Separator("Text")]
        [HelpMarker("This is a test string!")]
        public string Text = "Hello world!";

        public Color InspectorColor;

        private int ladderObject;

        private IntPtr discordImagePtr;
        private int width, height;

        [Space(10f)]
        public bool ImGuiTestOpen;
        public bool MainMenuOpen = false;
        public bool EnableTestImGuiDraw;

        #endregion

        #region Constructor
        public Main()
        {
            Instance = this;

            CreateHooks();

            OnlyRaiseKeyEventsWhenInGame = true;

            TheDelayedCaller = new DelayedCalling();

            // Subscribe to script events
            Initialized += Main_Initialized;
            Uninitialize += Main_Uninitialize;

            Tick += Main_Tick;
            KeyDown += Main_KeyDown;
            ProcessAutomobile += Main_ProcessAutomobile;
            ProcessCamera += Main_ProcessCamera;
            ScriptCommandReceived += Main_ScriptCommandReceived;
            OnFirstD3D9Frame += Main_OnFirstD3D9Frame;
            GameLoad += Main_GameLoad;
            GameLoadPriority += Main_GameLoadPriority;

            IngameStartup += Main_IngameStartup;

            // Runs every 3 seconds (3000 milliseconds = 3 seconds)
            WaitTick += Main_WaitTick;
            WaitTickInterval = 3000;

            OnImGuiRendering += Main_OnImGuiRendering;

            RAGE.OnWindowFocusChanged += CGame_OnWindowFocusChanged;
            RAGE.OnWndProcMessageReceived += RAGE_OnWndProcMessageReceived;

            GameHooks.OnIsNetworkGameRunning += GameHooks_OnIsNetworkGameRunning;
            GameHooks.OnDoPickupGlow += GameHooks_OnDoPickupGlow;
        }

        private void Main_GameLoad(object sender, EventArgs e)
        {
            IVGame.Console.Print("GameLoad called!");
        }
        private void Main_GameLoadPriority(object sender, EventArgs e)
        {
            IVGame.Console.Print("GameLoadPriority called!");
        }

        private HookCallback<int> GameHooks_OnDoPickupGlow()
        {
            return new HookCallback<int>(disablePickupGlow);
        }

        private void Main_IngameStartup(object sender, EventArgs e)
        {
            IVGame.Console.Print("IngameStartup called!");
        }

        public bool IsNetworkSession = false;
        private HookCallback<bool> GameHooks_OnIsNetworkGameRunning()
        {
            return new HookCallback<bool>(true, IsNetworkSession);
        }
        #endregion

        #region Functions
        private float Lerp(float a, float b, float t)
        {
            // Clamp t between 0 and 1
            t = Math.Max(0.0f, Math.Min(1.0f, t));

            return a + (b - a) * t;
        }
        #endregion

        private void CGame_OnWindowFocusChanged(bool focused)
        {
            if (focused)
            {
                IVGame.Console.PrintWarning("IN FOCUS");
            }
            else
            {
                IVGame.Console.PrintError("NOT IN FOCUS");
            }
        }
        private void Main_Initialized(object sender, EventArgs e)
        {
            hexEditorState = ImGuiIV_HexEditorState.AllocateNew();

            // 2 ways to register a custom console command for this script (Both do the same)
            RegisterConsoleCommand("Test1",                 (string[] args) => { IVGame.Console.PrintWarning("Custom command 'Test1' called!"); });
            IVGame.Console.RegisterCommand(this, "Test2",    (string[] args) => { IVGame.Console.PrintWarning("Custom command 'Test2' called!"); });

            // Read TestScripts settings file (TestScript.ini)
            if (Settings != null)
            {
                IVGame.Console.PrintWarning("bool: "    + Settings.GetBoolean("Section1", "bool", false).ToString());
                IVGame.Console.PrintWarning("int: "     + Settings.GetInteger("Section1", "int", -1).ToString());
                IVGame.Console.PrintWarning("float: "   + Settings.GetFloat("Section1", "float", -1.0f).ToString(CultureInfo.InvariantCulture));
                IVGame.Console.PrintWarning("quat: "    + Settings.GetQuaternion("Section1", "quat", Quaternion.Identity).ToString());
                IVGame.Console.PrintWarning("vec2: " + Settings.GetVector2("Section1", "vec2", Vector2.Zero).ToString());
                IVGame.Console.PrintWarning("vec3: " + Settings.GetVector3("Section1", "vec3", Vector3.Zero).ToString());
                IVGame.Console.PrintWarning("vec4: " + Settings.GetVector4("Section1", "vec4", Vector4.Zero).ToString());
                IVGame.Console.PrintWarning("color: " + Settings.GetColor("Section1", "color", Color.FromArgb(0, 0, 0, 0)).ToString());
                IVGame.Console.PrintWarning("key: " + Settings.GetKey("Section1", "key", Keys.None).ToString());

                // Add a new section to the ini
                if (Settings.AddSection("TEST_SECTION"))
                    // Section got added
                {
                    Settings.InsertAt(0, "; hello"); // Add "hello" comment at the beginning of the file

                    Settings.AddKeyToSection("TEST_SECTION", "New_Key"); // Add key to added section

                    Settings.InsertAt(Settings.GetTotalLineCount(), "; bye"); // Add "bye" comment at the end of the file

                    Settings.Save(); // Save changes
                }

                IVGame.Console.PrintWarning(string.Format("There are {0} total lines in the ini file.", Settings.GetTotalLineCount()));
                IVGame.Console.PrintWarning(Settings.ToString());
            }

            RegisterPhoneNumber("125-658-5374", () =>
            {
                ShowSubtitleMessage("OK!");
            });
        }
        private void Main_Uninitialize(object sender, EventArgs e)
        {
            hexEditorState.Delete();

            // It's a good pratice to unsubscribe from events that are not owned by the "Script" class
            RAGE.OnWindowFocusChanged -= CGame_OnWindowFocusChanged;
            RAGE.OnWndProcMessageReceived -= RAGE_OnWndProcMessageReceived;
        }

        private int tickThreadId;
        private int renderThreadId;
        private int processCameraThreadId;
        private int processVehicleThreadId;

        public float Alpha = 50f;
        private bool wasOnMission;
        private bool completedMission;
        private bool failedMission;

        private int storedFailedMissions;

        private static object animsListLockObj = new object();
        private List<AnimDetails> anims;
        private void Main_OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            renderThreadId = Thread.CurrentThread.ManagedThreadId;

            ImGuiTest();
            DrawAnimationList(ctx);

            if (completedMission)
                DrawMissionResult(ctx);
            if (ShowPickups)
                ShowPickupsInWorld(ctx);
            if (MainMenuOpen)
                MainMenu();

            if (EnableTestImGuiDraw)
            {
                DrawThreadWindow();
                DrawShapes(ctx);
            }
        }
        /// <summary>Lists the animations <see cref="TickAnimationMirror"/> found.</summary>
        private void DrawAnimationList(ImGuiIV_DrawingContext ctx)
        {
            lock (animsListLockObj)
            {
                if (anims != null)
                {
                    for (int i = 0; i < anims.Count; i++)
                    {
                        AnimDetails animDetails = anims[i];

                        string str = string.Format("AnimGroupId: {0}, AnimId: {1}, Off12: {2}, Off16: {3}, BlendData: {4} Off88: {5}, CurrentAnimTime: {6} ({7})", animDetails.AnimGroupId, animDetails.AnimId, animDetails.Offset12, animDetails.Offset16, animDetails.BlendDelta, animDetails.Offset88, animDetails.CurrentAnimTime, animDetails.CurrentAnimTimeNormalized);
                        ctx.AddText(new Vector2(64f, 64f + 16f * i), Color.Red, str);
                    }
                }
            }
        }
        /// <summary>Darkens the screen and shows how the last mission ended.</summary>
        private void DrawMissionResult(ImGuiIV_DrawingContext ctx)
        {
            float orgFringeScale = ctx.FringeScale;

            ctx.FringeScale = Alpha;

            Vector2 screenSize = ImGuiIV.MainViewport.Size;

            ctx.AddRect(Vector2.Zero,
                screenSize,
                Color.Black,
                0f, eImDrawFlags.None, 1f);

            ctx.FringeScale = orgFringeScale;

            string missionCompleteText = GET_STRING_FROM_TEXT_FILE("MISSION_PASSED");

            if (failedMission)
                missionCompleteText = GET_STRING_FROM_TEXT_FILE("MISSION_FAILED");

            Vector2 textSize = ImGuiIV.CalcTextSize(missionCompleteText);

            ctx.AddText((screenSize * 0.5f) - (textSize * 0.5f), Color.DarkGreen, missionCompleteText);
        }
        /// <summary>Shows on which thread each event runs.</summary>
        private void DrawThreadWindow()
        {
            ImGuiIV.Begin("Timeline Test Script");

            ImGuiIV.Text("tickThreadId: {0}", tickThreadId);
            ImGuiIV.Text("renderThreadId: {0}", renderThreadId);
            ImGuiIV.Text("processCameraThreadId: {0}", processCameraThreadId);
            ImGuiIV.Text("processVehicleThreadId: {0}", processVehicleThreadId);

            ImGuiIV.End();
        }
        /// <summary>Draws directly on the screen, without a window.</summary>
        private void DrawShapes(ImGuiIV_DrawingContext ctx)
        {
            ctx.AddLine(new Vector2(0f, 0f), new Vector2(800f, 800f), Color.Red, 1f);
            ctx.AddRectFilled(new Vector2(20f, 20f), new Vector2(40f, 40f), Color.Blue, 0f, eImDrawFlags.None);
            ctx.AddImageRotated(discordImagePtr, new RectangleF(new PointF(10f, 10f), new SizeF(width, height)), 0f, Color.White);
            ctx.AddText(new Vector2(300f, 200f), Color.Red, "Hello world!");
        }
        private void Main_OnFirstD3D9Frame(IntPtr devicePtr)
        {
            if (ImGuiIV.CreateTextureFromMemory(Properties.Resources.discordTestLogo, out IntPtr ptr, out int imageWidth, out int imageHeight, out eResult result))
            {
                discordImagePtr = ptr;
                width = imageWidth;
                height = imageHeight;
            }
        }

        private void RAGE_OnWndProcMessageReceived(IntPtr hWnd, uint msg, UIntPtr wParam, IntPtr lParam)
        {
            // Called for every window message of the game
        }

        private IVPed dummyPed;

        private int playerChar;

        private void Main_WaitTick(object sender, EventArgs e)
        {
            // Prints "Tick from WaitTick event!" every 3000 milliseconds (3 seconds) as set in the constructor of this script
            // IVGame.Console.Print("Tick from WaitTick event!");
        }

        private int mirrorPedHandle;

        private void Main_Tick(object sender, EventArgs e)
        {
            tickThreadId = Thread.CurrentThread.ManagedThreadId;

            while (MainThreadQueue.TryDequeue(out Action action))
                action?.Invoke();

            TheDelayedCaller.Process();

            UpdatePlayerState();

            if (ExperimentAnimationMirror) TickAnimationMirror();
            if (ExperimentDeathScreen) TickDeathScreen();
            if (ExperimentHudDebugSubtitles) TickHudDebugSubtitles();
            if (ExperimentPedPoolLogging) TickPedPoolLogging();
            if (ExperimentNetworkSessionTakeover) TickNetworkSessionTakeover();
            if (ExperimentNetworkKillerNotice) TickNetworkKillerNotice();
            if (ExperimentMissionOutcomeTracking) TickMissionOutcomeTracking();
            if (ExperimentWeaponLaserPointer) TickWeaponLaserPointer();
            if (ExperimentClientBroadcast) TickClientBroadcastExperiment();
            if (ExperimentBlackoutRadio) TickBlackoutRadio();
            if (ExperimentHostBroadcast) TickHostBroadcastExperiment();
            if (ExperimentFlashlights) TickFlashlights();
            if (ExperimentBusStopAnnouncement) TickBusStopAnnouncement();
            if (ExperimentEddieLowAmbush) TickEddieLowAmbush();
            if (ExperimentSecurityCameraLights) TickSecurityCameraLights();
            if (ExperimentDelayedCallerDemo) TickDelayedCallerDemo();
            if (ExperimentApiSmokeTests) TickApiSmokeTests();
        }

        /// <summary>Caches the player char handle and position used by the experiments below.</summary>
        private void UpdatePlayerState()
        {
            int playerIndex = CONVERT_INT_TO_PLAYERINDEX(GET_PLAYER_ID());
            GET_PLAYER_CHAR(playerIndex, out playerChar);
            GET_CHAR_COORDINATES(playerChar, out PlayerPos);
        }

        /// <summary>Mirrors the player's current animations onto a test ped; <see cref="KeySpawnMirrorPed"/> (re)spawns that ped.</summary>
        private void TickAnimationMirror()
        {
            // Proof of concept for syncing animations in a multiplayer mod.
            IVPed player = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());

            lock (animsListLockObj)
            {
                anims = player.TryGetAnimations();
            }

            if (mirrorPedHandle != 0)
            {
                IVPed mirrorPed = DOES_CHAR_EXIST(mirrorPedHandle) ? NativeWorld.GetPedInstanceFromHandle(mirrorPedHandle) : null;
                if (mirrorPed == null)
                {
                    // The ped was removed by the game (or the player); stop mirroring instead of throwing every tick.
                    mirrorPedHandle = 0;
                }
                else
                {
                    mirrorPed.CurrentHeading = player.CurrentHeading;

                    for (int i = 0; i < anims.Count; i++)
                        mirrorPed.PlayAnimationFromAnimDetails(anims[i]);
                }
            }

            if (ImGuiIV.IsKeyPressed(KeySpawnMirrorPed, false))
            {
                // Replace the previous mirror ped instead of leaking one per key press.
                if (mirrorPedHandle != 0 && DOES_CHAR_EXIST(mirrorPedHandle))
                    DELETE_CHAR(ref mirrorPedHandle);

                CREATE_CHAR((int)ePedType.PED_TYPE_CIV_MALE, (int)RAGE.AtStringHash("SUPERLOD"), PlayerPos + new Vector3(2f, 0f, 0f), out mirrorPedHandle, true);
                SET_CHAR_AS_MISSION_CHAR(mirrorPedHandle);
                UNLOCK_RAGDOLL(mirrorPedHandle, false);
            }
        }

        /// <summary>Blacks out the screen and mutes the world while the player is dead.</summary>
        private void TickDeathScreen()
        {
            if (IS_CHAR_DEAD(playerChar))
            {
                DRAW_RECT(0.5f, 0.5f, 1f, 1f, 0, 0, 0, 255);
                MUTE_GAMEWORLD_AND_POSITIONED_RADIO_FOR_TV(true);
            }
            else
            {
                MUTE_GAMEWORLD_AND_POSITIONED_RADIO_FOR_TV(false);
            }
        }

        private static readonly Color[] PassengerMarkerColors = { Color.Red, Color.Green, Color.Blue }; // front left, back right, back left

        private void Main_ProcessAutomobile(UIntPtr vehPtr)
        {
            processVehicleThreadId = Thread.CurrentThread.ManagedThreadId;

            if (!ExperimentPassengerSeatMarkers)
                return;

            UIntPtr[] passengers = IVVehicle.FromUIntPtr(vehPtr)?.Passengers;
            if (passengers == null)
                return;

            for (int i = 0; i < PassengerMarkerColors.Length; i++)
            {
                if (passengers[i] != UIntPtr.Zero)
                    DRAW_CHECKPOINT(IVPed.FromUIntPtr(passengers[i]).Matrix.Pos, 1f, PassengerMarkerColors[i]);
            }
        }
        private void Main_ProcessCamera(object sender, EventArgs e)
        {
            processCameraThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        // When this script receives a script command
        private object Main_ScriptCommandReceived(Script fromScript, object[] args, string command)
        {
            IVGame.Console.PrintWarning(string.Format("Received a script command from script {0}. Command: {1}", fromScript.GetName(), command));
            return "I received the command!";
        }

        private void Main_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.NumPad9:  ExplodeInFrontOfPlayer();   break;
                case Keys.B:        SpawnLadder();              break;
                case Keys.N:        DeleteLadder();             break;
                case Keys.NumPad6:  ClimbLadder();              break;
                case Keys.U:        FallAndGetUp();             break;
            }
        }
        private void ExplodeInFrontOfPlayer()
        {
            GET_CHAR_COORDINATES(playerChar, out Vector3 pos);

            GET_CHAR_HEADING(playerChar, out float heading);

            Vector3 v = Helper.GetPositionInFrontOfEntity(pos, Helper.HeadingToDirection(heading), 12f);

            ADD_EXPLOSION(v.X, v.Y, v.Z, (int)eExplosion.EXPLOSION_ROCKET, 10f, true, false, 0.5f);
        }
        private void SpawnLadder()
        {
            uint modelHash = RAGE.AtStringHash("nj04ladder04");
            IVStreaming.ScriptRequestModel((int)modelHash);
            IVStreaming.LoadAllRequestedModels(false);

            CREATE_OBJECT((int)modelHash, new Vector3(-543.246f, 1430.262f, 13.5f), out ladderObject, false);
            SET_OBJECT_HEADING(ladderObject, 0.08588995f);
            SET_OBJECT_ROTATION(ladderObject, -10f, 0f, 0f);
        }
        private void DeleteLadder()
        {
            if (ladderObject != 0)
                DELETE_OBJECT(ref ladderObject);
        }
        /// <summary>Gives the player a task of IV-SDK, which has more of them than the natives.</summary>
        private void ClimbLadder()
        {
            if (ladderObject != 0)
            {
                IVTask task = IVTaskComplexClimbLadder.Create(IVObject.FromUIntPtr(IVPools.GetObjectPool().GetFromHandle((uint)ladderObject)), 0, 1);
                IVTheScripts.GivePedScriptedTask((int)IVPools.GetPedPool().GetHandle(IVPlayerInfo.FindThePlayerPed()), task, 0);
            }
        }
        /// <summary>Runs a native task from a key event.</summary>
        private void FallAndGetUp()
        {
            int playerHandle = (int)IVPools.GetPedPool().GetHandle(IVPlayerInfo.FindThePlayerPed());

            // The key events do not run in a script thread of the game, which the task natives need. Tick does not need these two calls.
            IVTheScripts.SetDummyThread();
            _TASK_FALL_AND_GET_UP(playerHandle, 1, 1);
            IVTheScripts.RestorePreviousThread();

            ShowSubtitleMessage("Task from a key event");
        }
    }
}
