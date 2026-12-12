using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Linq;
using System.Reflection;

using System.Speech.Synthesis;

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

        private Vector3 CamOffsetUp;
        private Vector3 CamOffsetRight;
        private Vector3 CamOffsetPos;
        private Vector3 CamOffsetAt;

        public Vector3 CameraLightOffset = new Vector3(0.200f, -0.570f, 0.115f);

        public Vector3 CCTVCameraLightOffset = new Vector3(0.500f, 0.300f, 2.700f);
        public Vector3 CCTVCameraLightOffset2 = new Vector3(0.100f, 1.300f, 2.700f);
        public Vector3 CCTVCameraLightOffset3 = new Vector3(-0.600f, 0.800f, 2.700f);

        public Vector3 explosionPos;
        public int explosionType;

        [Speed(0.01f)]
        [Range(-1f, 1f)]
        public float explosionRange;

        private int checkPointId;

        private ImGuiIV_HexEditorState hexEditorState;

        #region Variables
        public Vector3 playerPos;

        [Separator("Text")]
        [HelpMarker("This is a test string!")]
        public string text = "Hello world!";

        public Color color;

        private int ladderObject;

        private IntPtr discordImagePtr;
        private int width, height;

        [Space(10f)]
        public bool ImGuiTestOpen;
        public bool MainMenuOpen = false;
        public bool EnableTestImGuiDraw;

        private int saveSlot;

        int selectedIndex = 0;

        // Values edited by the drag/slider widgets in the ImGui test window
        int widgetInt = 22;
        int[] widgetInt2 = new int[] { 69, 420 };
        int[] widgetInt3 = new int[] { 69, 420, 1337 };
        int[] widgetInt4 = new int[] { 69, 420, 1337, 5000 };

        float widgetFloat = 22.2f;
        float[] widgetFloat2 = new float[] { 69.2f, 420.1f };
        float[] widgetFloat3 = new float[] { 69.2f, 420.1f, 1337.7f };
        float[] widgetFloat4 = new float[] { 69.2f, 420.1f, 1337.7f, 5000f };
        #endregion

        // Works!
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CGame_showLoadscreenDelegate(
            [MarshalAs(UnmanagedType.I1)] bool a1,
            [MarshalAs(UnmanagedType.I1)] bool a2,
            [MarshalAs(UnmanagedType.I1)] bool a3);

        public CGame_showLoadscreenDelegate hookedShowLoadscreenFunc;
        public CGame_showLoadscreenDelegate originalShowLoadscreenFunc;
        public void CGame_showLoadscreenHook(bool a1, bool a2, bool a3)
        {
            IVGame.Console.PrintWarningEx("CGame_showLoadscreen - a1: {0}, a2: {1}, a3: {2}", a1, a2, a3);
            originalShowLoadscreenFunc(a1, a2, a3);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public unsafe delegate bool CEpisodes_IsEpisodeAvailableDelegate(void* pThis, int episodeId);
        public CEpisodes_IsEpisodeAvailableDelegate hookedIsEpisodeAvailableFunc;
        public CEpisodes_IsEpisodeAvailableDelegate originalIsEpisodeAvailableFunc;
        public unsafe bool IsEpisodeAvailableHook(void* pThis, int episodeId)
        {
            return true;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public unsafe delegate bool ShowMessageDelegate([MarshalAs(UnmanagedType.LPStr)] string msg, char a2, int a3);
        public ShowMessageDelegate hookedShowMessageFunc;
        public ShowMessageDelegate originalShowMessageFunc;
        public unsafe bool HookedShowMessage(string msg, char a2, int a3)
        {
            IVGame.Console.PrintWarningEx("showing message: {0}", msg);

            if (msg == "FE_NODLC2")
                return false;

            return originalShowMessageFunc(msg, a2, a3);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public unsafe delegate bool audSpeechAudioEntity_playSpeechDelegate(
            void* pThis,
            [MarshalAs(UnmanagedType.LPStr)] string speechGXT,
            [MarshalAs(UnmanagedType.I1)] bool a3,
            [MarshalAs(UnmanagedType.I1)] bool a4,
            [MarshalAs(UnmanagedType.U4)] uint a5,
            [MarshalAs(UnmanagedType.I4)] int a6,
            void* pEntity,
            [MarshalAs(UnmanagedType.U4)] uint a8,
            [MarshalAs(UnmanagedType.R4)] float a9,
            [MarshalAs(UnmanagedType.U4)] uint a10,
            [MarshalAs(UnmanagedType.I4)] int a11);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public unsafe delegate bool CWeaponData_fireSingleBullet(
            void* pThis,
            [MarshalAs(UnmanagedType.I4)] int pShooterPed,
            [MarshalAs(UnmanagedType.I4)] int a3,
            [MarshalAs(UnmanagedType.I4)] int a4,
            [MarshalAs(UnmanagedType.I4)] int a5,
            [MarshalAs(UnmanagedType.I1)] bool a6,
            [MarshalAs(UnmanagedType.I4)] int a7,
            [MarshalAs(UnmanagedType.I4)] int a8,
            [MarshalAs(UnmanagedType.R4)] float a9,
            [MarshalAs(UnmanagedType.R4)] float a10);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public unsafe delegate int CreateGunshotEventDelegate(
            void* pThis,
            void* pEntity,
            [MarshalAs(UnmanagedType.I4)] int a1,
            [MarshalAs(UnmanagedType.I4)] int a2,
            [MarshalAs(UnmanagedType.I4)] int a3);

        public static CreateGunshotEventDelegate hookedGunshotEventFunc;
        public static CreateGunshotEventDelegate originalGunshotEventFunc;
        public static unsafe int CreateGunshotEventHook(
            void* pThis,
            void* pEntity,
            int a1,
            int a2,
            int a3)
        {
            UIntPtr ent = new UIntPtr(pEntity);

            if (ent == IVPlayerInfo.FindThePlayerPed()) // This successfully makes peds deaf! Now i just need to change the sound of the gun...
                return 0;

            return originalGunshotEventFunc(pThis, pEntity, a1, a2, a3);
        }

        public static audSpeechAudioEntity_playSpeechDelegate hookedFunc;
        public static audSpeechAudioEntity_playSpeechDelegate originalFunc;
        public static unsafe bool playSpeechHook(
            void* pThis,
            string speechGXT,
            bool a3,
            bool a4,
            uint a5,
            int a6,
            void* pEntity,
            uint a8,
            float a9,
            uint a10,
            int a11)
        {
            // This is awesome! We can detect who spoke, and who this ped spoke to! Immersive speech mod incoming?
            UIntPtr speaker = new UIntPtr((uint)(pThis) - 1408);
            UIntPtr spokeTo = new UIntPtr(pEntity);

            if (speaker == IVPlayerInfo.FindThePlayerPed() && speechGXT == "GENERIC_INSULT")
            {
                if (spokeTo != UIntPtr.Zero)
                {
                    IVPed spokeToPed = IVPed.FromUIntPtr(spokeTo);

                    GET_CURRENT_BASIC_COP_MODEL(out uint m);
                    if (spokeToPed.GetCharModel() == m)
                    {
                        spokeToPed.SayAmbientSpeech("INTIMIDATE");
                        ALTER_WANTED_LEVEL(0, 1);
                    }
                }
            }

            return originalFunc(pThis, speechGXT, a3, a4, a5, a6, pEntity, a8, a9, a10, a11);
        }

        public static CWeaponData_fireSingleBullet hookedFireFunc;
        public static CWeaponData_fireSingleBullet originalFireFunc;
        public static unsafe bool fireSingleBulletHook(
            void* pThis,
            int pShooterPed,
            int a3,
            int a4,
            int a5,
            bool a6,
            int a7,
            int a8,
            float a9,
            float a10)
        {
            return originalFireFunc(pThis, pShooterPed, a3, a4, a5, a6, a7, a8, a9, a10);
        }

        // Play sound probably
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public unsafe delegate int MaybePlaySoundDelegate(
            [MarshalAs(UnmanagedType.U4)] uint soundHash,
            [MarshalAs(UnmanagedType.I1)] bool a2,
            [MarshalAs(UnmanagedType.I1)] bool a3,
            [MarshalAs(UnmanagedType.I1)] bool a4,
            [MarshalAs(UnmanagedType.I4)] int a5,
            [MarshalAs(UnmanagedType.I4)] int a6,
            [MarshalAs(UnmanagedType.I4)] int a7,
            [MarshalAs(UnmanagedType.I4)] int a8);
        public static MaybePlaySoundDelegate hookedMaybePlaySoundFunc;
        public static MaybePlaySoundDelegate originalMaybePlaySoundFunc;

        public static unsafe int MaybePlaySoundFunc(uint soundHash, bool a2, bool a3, bool a4, int a5, int a6, int a7, int a8)
        {
            return originalMaybePlaySoundFunc(soundHash, a2, a3, a4, a5, a6, a7, a8);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public unsafe delegate int CTaskSimpleRunNamedAnim_ctor_delegate(
            void* pThis,
            [MarshalAs(UnmanagedType.LPStr)] string a2,
            [MarshalAs(UnmanagedType.LPStr)] string a3,
            int a4,
            int a5,
            int a6,
            int a7,
            bool a8,
            bool a9,
            bool a10,
            int a11,
            bool a12,
            bool a13,
            int a14);
        public static CTaskSimpleRunNamedAnim_ctor_delegate hookedRunNamedAnimFunc;
        public static CTaskSimpleRunNamedAnim_ctor_delegate originalRunNamedAnimFunc;

        public static unsafe int HookedRunNamedAnim(
            void* pThis,
            string a2,
            string a3,
            int a4,
            int a5,
            int a6,
            int a7,
            bool a8,
            bool a9,
            bool a10,
            int a11,
            bool a12,
            bool a13,
            int a14)
        {
            Logger.LogWarningEx("a2: {0}, a3: {1}", a2, a3);
            return originalRunNamedAnimFunc(pThis, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public unsafe delegate void AssignScriptCommandToPedDelegate(int handle, void* task, int id);
        public static AssignScriptCommandToPedDelegate hookedAssignFunc;
        public static AssignScriptCommandToPedDelegate originalAssignFunc;
        public static unsafe void HookedAssignScriptCommandToPed(int handle, void* task, int id)
        {
            Logger.LogWarningEx("Task: {0}", (eTask)id);
            originalAssignFunc(handle, task, id);
        }

        #region Constructor
        public Main()
        {
            Instance = this;

            unsafe
            {
                IntPtr originalFuncPtr;
                hookedFunc = new audSpeechAudioEntity_playSpeechDelegate(playSpeechHook);
                ManagedMinHook.CreateHook(MemoryAccess.BaseAddress + 0x438AD0, hookedFunc, out originalFuncPtr);
                originalFunc = Marshal.GetDelegateForFunctionPointer<audSpeechAudioEntity_playSpeechDelegate>(originalFuncPtr);

                ManagedMinHook.EnableHook(MemoryAccess.BaseAddress + 0x438AD0);
            }

            {
                // Hook CGame::ShowLoadscreen
                IntPtr originalPtr;
                hookedShowLoadscreenFunc = new CGame_showLoadscreenDelegate(CGame_showLoadscreenHook);
                ManagedMinHook.CreateHook(MemoryAccess.BaseAddress + 0xA2CB0, hookedShowLoadscreenFunc, out originalPtr);
                originalShowLoadscreenFunc = Marshal.GetDelegateForFunctionPointer<CGame_showLoadscreenDelegate>(originalPtr);
                ManagedMinHook.EnableHook(MemoryAccess.BaseAddress + 0xA2CB0);
            }

            unsafe
            {
                // Hook CEpisode::IsEpisodeAvailable
                IntPtr originalPtr;
                hookedIsEpisodeAvailableFunc = new CEpisodes_IsEpisodeAvailableDelegate(IsEpisodeAvailableHook);
                ManagedMinHook.CreateHook(MemoryAccess.BaseAddress + 0x490970, hookedIsEpisodeAvailableFunc, out originalPtr);
                originalIsEpisodeAvailableFunc = Marshal.GetDelegateForFunctionPointer<CEpisodes_IsEpisodeAvailableDelegate>(originalPtr);
                ManagedMinHook.EnableHook(MemoryAccess.BaseAddress + 0x490970);
            }

            unsafe
            {
                // Hook ShowMessage
                IntPtr originalPtr;
                hookedShowMessageFunc = new ShowMessageDelegate(HookedShowMessage);
                ManagedMinHook.CreateHook(MemoryAccess.BaseAddress + 0x469160, hookedShowMessageFunc, out originalPtr);
                originalShowMessageFunc = Marshal.GetDelegateForFunctionPointer<ShowMessageDelegate>(originalPtr);
                ManagedMinHook.EnableHook(MemoryAccess.BaseAddress + 0x469160);
            }

            OnlyRaiseKeyEventsWhenInGame = true;

            TheDelayedCaller = new DelayedCalling();

            // Subscribe to script events
            Initialized += Main_Initialized;
            Uninitialize += Main_Uninitialize;

            Tick += Main_Tick;
            KeyDown += Main_KeyDown;
            ProcessPad += Main_ProcessPad;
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

        public bool isNetworkSession = false;
        private HookCallback<bool> GameHooks_OnIsNetworkGameRunning()
        {
            return new HookCallback<bool>(true, isNetworkSession);
        }
        #endregion

        #region Functions
        public Vector2 CoordToScreen(Vector3 pos)
        {
            GET_GAME_VIEWPORT_ID(out int viewportID);
            GET_VIEWPORT_POSITION_OF_COORD(pos, viewportID, out Vector2 screenPos);
            return screenPos;
        }
        public Vector2 SmoothVector(Vector2 v)
        {
            return new Vector2((float)Math.Round(v.X, 0), (float)Math.Round(v.Y, 0));
        }
        private float Lerp(float a, float b, float t)
        {
            // Clamp t between 0 and 1
            t = Math.Max(0.0f, Math.Min(1.0f, t));

            return a + (b - a) * t;
        }
        #endregion

        private List<int> scriptFire = new List<int>();

        #region Methods
        private void ImGuiTest()
        {
            if (ImGuiTestOpen)
            {
                ImGuiIV.Begin("test", ref ImGuiTestOpen, eImGuiWindowFlags.None);

                ImGuiIV.Button("Test122424");

                ImGuiIV.Text("Test Listbox below!");

                if (ImGuiIV.BeginListBox("test"))
                {
                    string[] items = new string[]
                    {
                        "test", "item", "catscmakaro", "test", "test2", "test3", "test4", "test5",
                    };

                    for (int i = 0; i < items.Length; i++)
                    {
                        if (ImGuiIV.Selectable(items[i], selectedIndex == i))
                            selectedIndex = i;
                    }

                    ImGuiIV.EndListBox();
                }

                Vector3 color = Vector3.Zero;
                if (ImGuiIV.ColorEdit3("test2", ref color, eImGuiColorEditFlags.Uint8 | eImGuiColorEditFlags.InputRGB))
                {
                    // color changed, convert to rgb
                }

                ImGuiIV.SeparatorText("DragInts");
                ImGuiIV.DragInt("Test DragInt!", ref widgetInt);
                ImGuiIV.DragInt2("Test DragInt2!", ref widgetInt2);
                ImGuiIV.DragInt3("Test DragInt3!", ref widgetInt3);
                ImGuiIV.DragInt4("Test DragInt4!", ref widgetInt4);

                ImGuiIV.SeparatorText("DragFloats");
                ImGuiIV.DragFloat("Test DragFloat!", ref widgetFloat);
                ImGuiIV.DragFloat2("Test DragFloat2!", ref widgetFloat2);
                ImGuiIV.DragFloat3("Test DragFloat3!", ref widgetFloat3);
                ImGuiIV.DragFloat4("Test DragFloat4!", ref widgetFloat4);

                ImGuiIV.SeparatorText("SliderInts");
                ImGuiIV.SliderInt("Test SliderInt!", ref widgetInt, 0, 5000);
                ImGuiIV.SliderInt2("Test SliderInt2!", ref widgetInt2, 0, 5000);
                ImGuiIV.SliderInt3("Test SliderInt3!", ref widgetInt3, 0, 5000);
                ImGuiIV.SliderInt4("Test SliderInt4!", ref widgetInt4, 0, 5000);

                ImGuiIV.SeparatorText("SliderFloats");
                ImGuiIV.SliderFloat("Test SliderFloat!", ref widgetFloat, 0f, 5000f);
                ImGuiIV.SliderFloat2("Test SliderFloat2!", ref widgetFloat2, 0f, 5000f);
                ImGuiIV.SliderFloat3("Test SliderFloat3!", ref widgetFloat3, 0f, 5000f);
                ImGuiIV.SliderFloat4("Test SliderFloat4!", ref widgetFloat4, 0f, 5000f);

                ImGuiIV.SeparatorText("Inputs");

                ImGuiIV.InputText("Input text", ref text);

                ImGuiIV.Text("CarLodDistanceHigh: {0}", IVVisibilityPlugins.CarLodDistanceHigh);
                ImGuiIV.Text("CarLodDistanceMed: {0}", IVVisibilityPlugins.CarLodDistanceMed);

                ImGuiIV.Dummy();
                ImGuiIV.Text("PedInCarLodDistanceHigh: {0}", IVVisibilityPlugins.PedInCarLodDistanceHigh);
                ImGuiIV.Dummy();

                ImGuiIV.Text("PedLodDistanceHigh: {0}", IVVisibilityPlugins.PedLodDistanceHigh);
                ImGuiIV.Text("PedLodDistanceMed: {0}", IVVisibilityPlugins.PedLodDistanceMed);
                ImGuiIV.Text("PedLodDistanceLow: {0}", IVVisibilityPlugins.PedLodDistanceLow);

                ImGuiIV.Dummy();
                ImGuiIV.Text("PedLodDistanceSlod: {0}", IVVisibilityPlugins.PedLodDistanceSlod);

                ImGuiIV.End();
            }
        }

        private string soundNameInput;
        private List<string> soundNames = new List<string>();

        // Pickup
        private float tempPickupBlipsRange = 50f;
        private int tempPickupBlipsType;
        private bool createBlipForPickup;
        private string pickupModel = "amb_pickaxe";
        private int handleOfLastCreatedPickup = -1;
        private Vector3 pickupRotation;
        private int pickupType;
        private int selectedPickupIndexToCreateTempBlipFor;

        // ImgFiles

        private float spinnerRadius = 1f;
        private int spinnerBars = 5;
        private float knobValue;
        private void MainMenu(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            if (!MainMenuOpen)
                return;

            ImGuiIV.Begin("Script Test Window", ref MainMenuOpen, eImGuiWindowFlags.None);

            //// Change the RadPerDeg value which could mess up the game!

            ImGuiIV.DragFloat("radius", ref spinnerRadius, 0.1f);
            ImGuiIV.DragInt("bars", ref spinnerBars, 0.1f);
            ImGuiIV.SpinnerFluid("testspinner", spinnerRadius, Color.White, 2f, spinnerBars);
            ImGuiIV.Knob("testknob", ref knobValue, 0f, 10f);

            ImGuiIV.InputText("Enter sound name to add to sound task list", ref soundNameInput);
            if (ImGuiIV.Button("Add to task list"))
            {
                soundNames.Add(soundNameInput);
            }
            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Clear task list"))
            {
                soundNames.Clear();
            }
            ImGuiIV.TextUnformatted("Sounds in task list: {0}", soundNames.Count);

            if (ImGuiIV.Button("Play sounds from task list in order"))
            {
                for (int i = 0; i < soundNames.Count; i++)
                {
                    string soundName = soundNames[i];

                    TheDelayedCaller.Add(TimeSpan.FromSeconds((i + 1) * 0.1d), "Main", () =>
                    {
                        PLAY_SOUND_FRONTEND(-1, soundName);
                    });
                }
            }

            //// ZMenu FirstPerson

            ImGuiIV.CheckBox("Test ImGui Window Open", ref ImGuiTestOpen);
            ImGuiIV.CheckBox("Enable Test ImGui Drawing", ref EnableTestImGuiDraw);

            ImGuiIV.DragFloat3("Offset Up", ref CamOffsetUp);
            ImGuiIV.DragFloat3("Offset Right", ref CamOffsetRight);
            ImGuiIV.DragFloat3("Offset Pos", ref CamOffsetPos);
            ImGuiIV.DragFloat3("Offset At", ref CamOffsetAt);

            ImGuiIV.Text("LastCheckpointId: {0}", checkPointId);

            if (ImGuiIV.Button("Create checkpoint"))
            {
                IVPed playerPedNEW = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
                checkPointId = CREATE_CHECKPOINT(0, playerPedNEW.Matrix.Pos.X, playerPedNEW.Matrix.Pos.Y, playerPedNEW.Matrix.Pos.Z, 0f, 0f, 0f, 1f);
            }
            if (ImGuiIV.Button("set position for explosion"))
            {
                IVPed playerPedNEW = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
                explosionPos = playerPedNEW.Matrix.Pos;
            }
            ImGuiIV.Combo("explosion type", ref explosionType, Consts.EXPLOSION_TYPES);
            ImGuiIV.DragFloat("explosion range", ref explosionRange);
            if (ImGuiIV.Button("spawn explosion"))
            {
                NativeWorld.AddExplosion(explosionPos, (eExplosion)explosionType, explosionRange);
            }

            if (ImGuiIV.Button("spawn fire"))
            {
                IVPed playerPedNEW = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
                scriptFire.Add(START_SCRIPT_FIRE(NativeWorld.GetGroundPosition(playerPedNEW.Matrix.Pos), 25, 3));
            }
            if (ImGuiIV.Button("despawn all fires"))
            {
                for (int i = 0; i < scriptFire.Count; i++)
                {
                    REMOVE_SCRIPT_FIRE(scriptFire[i]);
                }
            }

            ImGuiIV.Dummy(new Vector2(0f, 10f));

            if (ImGuiIV.BeginTabBar("##TestTabBar"))
            {
                if (ImGuiIV.BeginTabItem("Other"))
                {
                    GET_GAME_TIMER(out uint timer);

                    ImGuiIV.Text("GameTimer: {0}", timer);
                    ImGuiIV.Text("FrameCount: {0}", GET_FRAME_COUNT());

                    ImGuiIV.EndTabItem();
                }

                IVGameTab();
                IVRestartTab();
                IVStreamingTab();
                IVVisibilityPluginsTab();
                IVPcSaveTab();
                IVGenericGameStorageTab();
                IVStatsTab();
                IVPlayerInfoTab();
                IVTimerTab();
                IVWeatherTab();
                IVPickupsTab();
                IVPhoneTab();
                IVPadTab();
                IVPoolsTab();

                CurrentPlayerPed(IVPlayerInfo.FindThePlayerPed());
                CurrentVehicleTab(IVPlayerInfo.FindThePlayerPed());

                DummyPedFlagsTab();

                FiFileTest();
                ImgFilesTest();
                HexEditorTest();

                ImGuiIV.EndTabBar();
            }

            ImGuiIV.End();
        }

        private void IVGameTab()
        {
            if (ImGuiIV.BeginTabItem("IVGame"))
            {
                ImGuiIV.Text("Bounds: {0}", IVGame.Bounds);

                ImGuiIV.EndTabItem();
            }
        }
        private void IVRestartTab()
        {
            if (ImGuiIV.BeginTabItem("IVRestart"))
            {
                if (ImGuiIV.Button("Save"))
                    IVRestart.Save();
                ImGuiIV.SameLine();
                if (ImGuiIV.Button("Load"))
                    IVRestart.Load();

                ImGuiIV.Separator();

                int ExtraPoliceStationRestartWhenToUse = (int)IVRestart.ExtraPoliceStationRestartWhenToUse; ImGuiIV.DragInt("ExtraPoliceStationRestartWhenToUse", ref ExtraPoliceStationRestartWhenToUse, 0, int.MaxValue); IVRestart.ExtraPoliceStationRestartWhenToUse = (uint)ExtraPoliceStationRestartWhenToUse;
                float ExtraPoliceStationRestartHeading = IVRestart.ExtraPoliceStationRestartHeading; ImGuiIV.DragFloat("ExtraPoliceStationRestartHeading", ref ExtraPoliceStationRestartHeading); IVRestart.ExtraPoliceStationRestartHeading = ExtraPoliceStationRestartHeading;
                Vector3 ExtraPoliceStationRestartCoors = IVRestart.ExtraPoliceStationRestartCoors; ImGuiIV.DragFloat3("ExtraPoliceStationRestartCoors", ref ExtraPoliceStationRestartCoors); IVRestart.ExtraPoliceStationRestartCoors = ExtraPoliceStationRestartCoors;

                int ExtraHospitalRestartWhenToUse = (int)IVRestart.ExtraHospitalRestartWhenToUse; ImGuiIV.DragInt("ExtraHospitalRestartWhenToUse", ref ExtraHospitalRestartWhenToUse, 0, int.MaxValue); IVRestart.ExtraHospitalRestartWhenToUse = (uint)ExtraHospitalRestartWhenToUse;
                float ExtraHospitalRestartHeading = IVRestart.ExtraHospitalRestartHeading; ImGuiIV.DragFloat("ExtraHospitalRestartHeading", ref ExtraHospitalRestartHeading); IVRestart.ExtraHospitalRestartHeading = ExtraHospitalRestartHeading;
                Vector3 ExtraHospitalRestartCoors = IVRestart.ExtraHospitalRestartCoors; ImGuiIV.DragFloat3("ExtraHospitalRestartCoors", ref ExtraHospitalRestartCoors); IVRestart.ExtraHospitalRestartCoors = ExtraHospitalRestartCoors;

                bool FadeInAfterNextDeath = IVRestart.FadeInAfterNextDeath; ImGuiIV.CheckBox("FadeInAfterNextDeath", ref FadeInAfterNextDeath); IVRestart.FadeInAfterNextDeath = FadeInAfterNextDeath;
                float OverrideHeading = IVRestart.OverrideHeading; ImGuiIV.DragFloat("OverrideHeading", ref OverrideHeading); IVRestart.OverrideHeading = OverrideHeading;
                Vector3 OverridePosition = IVRestart.OverridePosition; ImGuiIV.DragFloat3("OverridePosition", ref OverridePosition); IVRestart.OverridePosition = OverridePosition;
                bool OverrideRestart = IVRestart.OverrideRestart; ImGuiIV.CheckBox("OverrideRestart", ref OverrideRestart); IVRestart.OverrideRestart = OverrideRestart;

                int PoliceRestartWhenToUse = IVRestart.PoliceRestartWhenToUse; ImGuiIV.DragInt("PoliceRestartWhenToUse", ref PoliceRestartWhenToUse); IVRestart.PoliceRestartWhenToUse = PoliceRestartWhenToUse;
                float PoliceRestartHeadings = IVRestart.PoliceRestartHeadings; ImGuiIV.DragFloat("PoliceRestartHeadings", ref PoliceRestartHeadings); IVRestart.PoliceRestartHeadings = PoliceRestartHeadings;
                Vector3 PoliceRestartPoints = IVRestart.PoliceRestartPoints; ImGuiIV.DragFloat3("PoliceRestartPoints", ref PoliceRestartPoints); IVRestart.PoliceRestartPoints = PoliceRestartPoints;

                int NumberOfSafehouses = (int)IVRestart.NumberOfSafehouses; ImGuiIV.DragInt("NumberOfSafehouses", ref NumberOfSafehouses); IVRestart.NumberOfSafehouses = (uint)NumberOfSafehouses;
                int NumberOfPoliceRestarts = (int)IVRestart.NumberOfPoliceRestarts; ImGuiIV.DragInt("NumberOfPoliceRestarts", ref NumberOfPoliceRestarts); IVRestart.NumberOfPoliceRestarts = (uint)NumberOfPoliceRestarts;
                int NumberOfHospitalRestarts = (int)IVRestart.NumberOfHospitalRestarts; ImGuiIV.DragInt("NumberOfHospitalRestarts", ref NumberOfHospitalRestarts); IVRestart.NumberOfHospitalRestarts = (uint)NumberOfHospitalRestarts;

                if (ImGuiIV.BeginListBox("Hospital Restart Points"))
                {
                    for (int i = 0; i < IVRestart.HospitalRestartPoints.Length; i++)
                    {
                        Vector3 p = IVRestart.HospitalRestartPoints[i];
                        float heading = IVRestart.HospitalRestartHeadings[i];
                        int whenToUse = IVRestart.HospitalRestartWhenToUse[i];

                        ImGuiIV.Text("Pos: {0}, Head: {1}, WhenToUse: {2}", p, heading, whenToUse);
                    }

                    ImGuiIV.EndListBox();
                }
                if (ImGuiIV.BeginListBox("Safehouses"))
                {
                    for (int i = 0; i < IVRestart.Safehouses.Length; i++)
                    {
                        IVSafehouse safehouse = IVRestart.Safehouses[i];
                        ImGuiIV.Text("Name: {0}, Enabled: {1}, Pos: {2}, Head: {3}, WhenToUse: {4}", safehouse.Name, safehouse.Enabled, safehouse.Position, safehouse.Heading, safehouse.WhenToUse);
                    }

                    ImGuiIV.EndListBox();
                }

                ImGuiIV.EndTabItem();
            }
        }
        private void IVStreamingTab()
        {
            if (ImGuiIV.BeginTabItem("IVStreaming"))
            {
                bool DisableStreaming = IVStreaming.DisableStreaming; ImGuiIV.CheckBox("DisableStreaming", ref DisableStreaming); IVStreaming.DisableStreaming = DisableStreaming;
                int PedModelBudget = (int)IVStreaming.PedModelBudget; ImGuiIV.DragInt("PedModelBudget", ref PedModelBudget, 0, int.MaxValue); IVStreaming.PedModelBudget = (uint)PedModelBudget;
                int VehicleModelBudget = (int)IVStreaming.VehicleModelBudget; ImGuiIV.DragInt("VehicleModelBudget", ref VehicleModelBudget, 0, int.MaxValue); IVStreaming.VehicleModelBudget = (uint)VehicleModelBudget;

                ImGuiIV.EndTabItem();
            }
        }
        private void IVVisibilityPluginsTab()
        {
            if (ImGuiIV.BeginTabItem("IVVisibilityPlugins"))
            {
                string StipplePath = IVVisibilityPlugins.StipplePath;

                if (ImGuiIV.InputText("StipplePath", ref StipplePath))
                {
                    IVVisibilityPlugins.StipplePath = StipplePath;
                }

                float CarLodDistanceMed = IVVisibilityPlugins.CarLodDistanceMed; ImGuiIV.DragFloat("CarLodDistanceMed", ref CarLodDistanceMed); IVVisibilityPlugins.CarLodDistanceMed = CarLodDistanceMed;
                float CarLodDistanceHigh = IVVisibilityPlugins.CarLodDistanceHigh; ImGuiIV.DragFloat("CarLodDistanceHigh", ref CarLodDistanceHigh); IVVisibilityPlugins.CarLodDistanceHigh = CarLodDistanceHigh;

                float PedLodDistanceSlod = IVVisibilityPlugins.PedLodDistanceSlod; ImGuiIV.DragFloat("PedLodDistanceSlod", ref PedLodDistanceSlod); IVVisibilityPlugins.PedLodDistanceSlod = PedLodDistanceSlod;
                float PedLodDistanceVlow = IVVisibilityPlugins.PedLodDistanceVlow; ImGuiIV.DragFloat("PedLodDistanceVlow", ref PedLodDistanceVlow); IVVisibilityPlugins.PedLodDistanceVlow = PedLodDistanceVlow;
                float PedLodDistanceLow = IVVisibilityPlugins.PedLodDistanceLow; ImGuiIV.DragFloat("PedLodDistanceLow", ref PedLodDistanceLow); IVVisibilityPlugins.PedLodDistanceLow = PedLodDistanceLow;
                float PedLodDistanceMed = IVVisibilityPlugins.PedLodDistanceMed; ImGuiIV.DragFloat("PedLodDistanceMed", ref PedLodDistanceMed); IVVisibilityPlugins.PedLodDistanceMed = PedLodDistanceMed;
                float PedInCarLodDistanceHigh = IVVisibilityPlugins.PedInCarLodDistanceHigh; ImGuiIV.DragFloat("PedInCarLodDistanceHigh", ref PedInCarLodDistanceHigh); IVVisibilityPlugins.PedInCarLodDistanceHigh = PedInCarLodDistanceHigh;
                float PedLodDistanceHigh = IVVisibilityPlugins.PedLodDistanceHigh; ImGuiIV.DragFloat("PedLodDistanceHigh", ref PedLodDistanceHigh); IVVisibilityPlugins.PedLodDistanceHigh = PedLodDistanceHigh;

                ImGuiIV.EndTabItem();
            }
        }
        private void IVPcSaveTab()
        {
            if (ImGuiIV.BeginTabItem("IVPcSave"))
            {
                ImGuiIV.SliderInt("Save Slot", ref saveSlot, 0, 12);

                if (ImGuiIV.Button("Save"))
                    IVPcSave.SaveSlot(saveSlot);
                if (ImGuiIV.Button("Load"))
                    IVPcSave.LoadSlot(saveSlot);

                ImGuiIV.EndTabItem();
            }
        }
        private void IVGenericGameStorageTab()
        {
            if (ImGuiIV.BeginTabItem("IVGenericGameStorage"))
            {
                string s = IVGenericGameStorage.ValidSaveName;

                if (ImGuiIV.InputText("ValidSaveName", ref s))
                {
                    IVGenericGameStorage.ValidSaveName = s;
                }

                ImGuiIV.EndTabItem();
            }
        }
        private void IVStatsTab()
        {
            if (ImGuiIV.BeginTabItem("IVStats"))
            {
                string s = IVStats.LastMissionPassedName;

                ImGuiIV.BeginDisabled();
                ImGuiIV.InputText("LastMissionPassedName", ref s);
                ImGuiIV.EndDisabled();

                ImGuiIV.EndTabItem();
            }
        }
        private void IVPlayerInfoTab()
        {
            if (ImGuiIV.BeginTabItem("IVPlayerInfo"))
            {
                IVPlayerInfo ptr = IVPlayerInfo.GetPlayerInfo(0);

                if (ptr != null)
                    ImGuiIV.Text("Address: {0} ({1})", ptr.GetUIntPtr().ToUInt32().ToString(), ptr.GetUIntPtr().ToUInt32().ToString("X"));

                ImGuiIV.EndTabItem();
            }
        }
        private void IVTimerTab()
        {
            if (ImGuiIV.BeginTabItem("IVTimer"))
            {
                ImGuiIV.Text("CodePause: {0}", IVTimer.CodePause);
                ImGuiIV.Text("UserPause: {0}", IVTimer.UserPause);
                ImGuiIV.Text("FrameCounter: {0}", IVTimer.FrameCounter);
                ImGuiIV.Text("TimeInMilliseconds: {0}", IVTimer.TimeInMilliseconds);
                ImGuiIV.Text("MinTimeStep: {0}", IVTimer.MinTimeStep);
                ImGuiIV.Text("MaxTimeStep: {0}", IVTimer.MaxTimeStep);
                ImGuiIV.Text("TimeStep: {0}", IVTimer.TimeStep);
                ImGuiIV.Text("TimeStepNonClipped: {0}", IVTimer.TimeStepNonClipped);
                ImGuiIV.Text("TimeScale: {0}", IVTimer.TimeScale);
                ImGuiIV.Text("TimeScale2: {0}", IVTimer.TimeScale2);
                ImGuiIV.Text("TimeScale3: {0}", IVTimer.TimeScale3);
                ImGuiIV.Text("IsPaused: {0}", IVTimer.GetIsPaused());

                ImGuiIV.EndTabItem();
            }
        }
        private void IVWeatherTab()
        {
            if (ImGuiIV.BeginTabItem("IVWeather"))
            {
                int ForcedWeatherType = IVWeather.ForcedWeatherType; ImGuiIV.DragInt("ForcedWeatherType", ref ForcedWeatherType); IVWeather.ForcedWeatherType = ForcedWeatherType;
                int OldWeatherType = IVWeather.OldWeatherType; ImGuiIV.DragInt("OldWeatherType", ref OldWeatherType); IVWeather.OldWeatherType = OldWeatherType;
                int NewWeatherType = IVWeather.NewWeatherType; ImGuiIV.DragInt("NewWeatherType", ref NewWeatherType); IVWeather.NewWeatherType = NewWeatherType;
                float InterpolationValue = IVWeather.InterpolationValue; ImGuiIV.DragFloat("InterpolationValue", ref InterpolationValue); IVWeather.InterpolationValue = InterpolationValue;
                int WeatherTypeInList = IVWeather.WeatherTypeInList; ImGuiIV.DragInt("WeatherTypeInList", ref WeatherTypeInList); IVWeather.WeatherTypeInList = WeatherTypeInList;
                float Rain = IVWeather.Rain; ImGuiIV.DragFloat("Rain", ref Rain); IVWeather.Rain = Rain;

                ImGuiIV.EndTabItem();
            }
        }

        private bool disablePickupGlow;
        private void IVPickupsTab()
        {
            if (ImGuiIV.BeginTabItem("IVPickups"))
            {
                ImGuiIV.SeparatorText("Main");
                if (ImGuiIV.Button("Shutdown"))
                    IVPickups.Shutdown();
                if (ImGuiIV.Button("Reset"))
                    IVPickups.Reset();

                ImGuiIV.CheckBox("Disable Pickup Glow Effect", ref disablePickupGlow);

                ImGuiIV.Spacing();
                ImGuiIV.SeparatorText("Debug");
                ImGuiIV.CheckBox("Show pickups in range", ref ShowPickups);
                ImGuiIV.DragFloat("Range", ref ShowPickupsAtDistance);

                ImGuiIV.Spacing();
                ImGuiIV.SeparatorText("Temporary Radar Blips For Pickups In Area");

                ImGuiIV.TextDisabled("Create temp pickup radar blips options");
                ImGuiIV.DragFloat("Range", ref tempPickupBlipsRange);
                ImGuiIV.SliderInt("Type", ref tempPickupBlipsType, 0, 20);

                if (ImGuiIV.Button("Create"))
                    IVPickups.CreateTemporaryRadarBlipsForPickupsInArea(playerPos, tempPickupBlipsRange, tempPickupBlipsType);
                ImGuiIV.SameLine();
                if (ImGuiIV.Button("Remove"))
                    IVPickups.RemoveTemporaryRadarBlipsForPickups();

                ImGuiIV.Spacing();
                ImGuiIV.SeparatorText("Temporary Radar Blip For Pickup");

                ImGuiIV.TextDisabled("Create temp pickup radar blips options");
                ImGuiIV.DragInt("SelectedPickupIndexToCreateTempBlipFor", ref selectedPickupIndexToCreateTempBlipFor);

                if (ImGuiIV.Button("Create temp blip"))
                {
                    IVPickup p = IVPickups.Pickups[selectedPickupIndexToCreateTempBlipFor];

                    int tempBlipHandle = IVPickups.CreateTemporaryRadarBlipForPickup(p.Position, selectedPickupIndexToCreateTempBlipFor);
                    IVGame.Console.PrintWarning("CreateTemporaryRadarBlipForPickup returned: " + tempBlipHandle.ToString());
                    p.Blip = tempBlipHandle;
                }

                ImGuiIV.Spacing();
                ImGuiIV.SeparatorText("Pickups");

                ImGuiIV.TextDisabled("Create new pickup options");
                ImGuiIV.DragFloat3("Rotation", ref pickupRotation);
                ImGuiIV.SliderInt("Type", ref pickupType, 0, 50);
                ImGuiIV.InputText("Model", ref pickupModel);
                ImGuiIV.CheckBox("MaybeBlipRelated", ref createBlipForPickup);

                if (ImGuiIV.Button("Create new"))
                {
                    uint hash = RAGE.AtStringHash(pickupModel);
                    IVModelInfo.GetModelInfo(hash, out int index);

                    handleOfLastCreatedPickup = IVPickups.CreatePickup(playerPos + new Vector3(4f, 0f, 0f), pickupRotation, index, pickupType, true, false, createBlipForPickup, 0, 1, 0);
                    IVGame.Console.PrintWarning("CreatePickup returned: " + handleOfLastCreatedPickup);

                    if (handleOfLastCreatedPickup != -1)
                        IVGame.Console.PrintWarning("Does pickup exist: " + DOES_PICKUP_EXIST(handleOfLastCreatedPickup).ToString());
                }
                if (handleOfLastCreatedPickup != -1)
                {
                    if (ImGuiIV.Button(string.Format("Remove last created pickup by its handle ({0})", handleOfLastCreatedPickup)))
                    {
                        IVGame.Console.PrintWarning("RemovePickup returned: " + IVPickups.RemovePickup(handleOfLastCreatedPickup));
                        handleOfLastCreatedPickup = -1;
                    }
                }

                ImGuiIV.EndTabItem();
            }
        }
        private void IVPhoneTab()
        {
            if (ImGuiIV.BeginTabItem("IVPhone"))
            {
                IVPhoneInfo info = IVPhoneInfo.ThePhoneInfo;

                ImGuiIV.Text("PTR: {0}", info.GetUIntPtr().ToUInt32().ToString("X"));

                ImGuiIV.Text("State: {0}", info.State);
                ImGuiIV.Text("_f180: {0}", info._f180);
                ImGuiIV.Text("_f184: {0}", info._f184);
                ImGuiIV.Text("_f188: {0}", info._f188);
                ImGuiIV.Text("_f18C: {0}", info._f18C);
                ImGuiIV.Text("_f190: {0}", info._f190);
                ImGuiIV.Text("_f194: {0}", info._f194);
                ImGuiIV.Text("_f198: {0}", info._f198);
                ImGuiIV.Text("_f19C: {0}", info._f19C);
                ImGuiIV.Text("_f1A0: {0}", info._f1A0);
                ImGuiIV.Text("PhoneType: {0}", info.PhoneType);
                ImGuiIV.Text("_f1A8: {0}", info._f1A8);
                ImGuiIV.Text("_f1AC: {0}", info._f1AC);
                ImGuiIV.Text("_f1B0: {0}", info._f1B0);
                ImGuiIV.Text("_f1B4: {0}", info._f1B4);
                ImGuiIV.Text("_f1B8: {0}", info._f1B8);
                ImGuiIV.Text("_f1BC: {0}", info._f1BC);
                ImGuiIV.Text("_f1C0: {0}", info._f1C0);
                ImGuiIV.Text("_f1C4: {0}", info._f1C4);
                ImGuiIV.Text("_f1C8: {0}", info._f1C8);
                ImGuiIV.Text("_f1CC: {0}", info._f1CC);
                ImGuiIV.Text("_f1D0: {0}", info._f1D0);
                ImGuiIV.Text("_f1D4: {0}", info._f1D4);
                ImGuiIV.Text("_f1D8: {0}", info._f1D8);
                ImGuiIV.Text("_f1DC: {0}", info._f1DC);
                ImGuiIV.Text("_f1E0: {0}", info._f1E0);
                ImGuiIV.Text("DisablePhone: {0}", info.DisablePhone);
                ImGuiIV.Text("RingtoneID: {0}", info.RingtoneID);
                ImGuiIV.Text("Ringtype: {0}", info.Ringtype);
                ImGuiIV.Text("_f1F0: {0}", info._f1F0);
                ImGuiIV.Text("_f1F4: {0}", info._f1F4);
                ImGuiIV.Text("_f1F8: {0}", info._f1F8);
                ImGuiIV.Text("_f208: {0}", info._f208);
                ImGuiIV.Text("_f213: {0}", info._f213);
                ImGuiIV.Text("_f214: {0}", info._f214);
                ImGuiIV.Text("_f218: {0}", info._f218);
                ImGuiIV.Text("_f221: {0}", info._f221);
                ImGuiIV.Text("_f222: {0}", info._f222);
                ImGuiIV.Text("_f223: {0}", info._f223);
                ImGuiIV.Text("_f224: {0}", info._f224);
                ImGuiIV.Text("_f228: {0}", info._f228);
                ImGuiIV.Text("_f230: {0}", info._f230);
                ImGuiIV.Text("_f232: {0}", info._f232);
                ImGuiIV.Text("_f234: {0}", info._f234);
                ImGuiIV.Text("_f23C: {0}", info._f23C);
                ImGuiIV.Text("_f240: {0}", info._f240);
                ImGuiIV.Text("_f244: {0}", info._f244);
                ImGuiIV.Text("_f248: {0}", info._f248);
                ImGuiIV.Text("_f24C: {0}", info._f24C);
                ImGuiIV.Text("SleepMode: {0}", info.SleepMode);

                ImGuiIV.EndTabItem();
            }
        }
        private void IVPadTab()
        {
            if (ImGuiIV.BeginTabItem("IVPad"))
            {
                IVPad pad = IVPad.GetPad();

                for (int i = 0; i < pad.Values.Length; i++)
                {
                    IVPadValues values = pad.Values[i];
                    ePadControls e = (ePadControls)i;

                    ImGuiIV.TextUnformatted("{0} ({1}): {2}", i, e, values.CurrentValue);
                }

                ImGuiIV.EndTabItem();
            }
        }
        private void IVPoolsTab()
        {
            if (ImGuiIV.BeginTabItem("IVPools"))
            {
                if (ImGuiIV.TreeNode("PedIntelligence Pool"))
                {
                    IVPool pool = IVPools.GetPedIntelligencePool();
                    for (int i = 0; i < pool.Count; i++)
                    {
                        UIntPtr ptr = pool.Get(i);

                        if (ptr == UIntPtr.Zero)
                            continue;

                        if (ImGuiIV.TreeNode(string.Format("{0}##PedIntelligencePool", i)))
                        {
                            IVPedIntelligence pedIntelligence = IVPedIntelligence.FromUIntPtr(ptr);
                            ImGuiIV.TextUnformatted("OwnerPed: {0}", pedIntelligence.OwnerPed.ToUInt32().ToString("X"));
                            ImGuiIV.TextUnformatted("SenseRange1: {0}", pedIntelligence.SenseRange1);
                            ImGuiIV.TextUnformatted("SenseRange2: {0}", pedIntelligence.SenseRange2);

                            IVPedTasks tasks = pedIntelligence.Tasks;
                            if (tasks != null)
                            {
                                if (ImGuiIV.TreeNode(string.Format("Tasks##PedIntelligenceTasksPool_{0}", i)))
                                {
                                    // Primary Tasks
                                    ImGuiIV.SeparatorText("Primary Tasks");
                                    IVTask[] primaryTasks = tasks.PrimaryTasks;
                                    for (int t = 0; t < primaryTasks.Length; t++)
                                    {
                                        IVTask task = primaryTasks[t];

                                        if (task != null)
                                            ImGuiIV.TextUnformatted("{0} - IsSimple: {1}, Type: {2}", t, task.IsSimple(), task.GetTaskType());
                                    }

                                    // Secondary Tasks
                                    ImGuiIV.SeparatorText("Secondary Tasks");
                                    IVTask[] secondaryTasks = tasks.SecondaryTasks;
                                    for (int t = 0; t < secondaryTasks.Length; t++)
                                    {
                                        IVTask task = secondaryTasks[t];

                                        if (task != null)
                                            ImGuiIV.TextUnformatted("{0} - IsSimple: {1}, Type: {2}", t, task.IsSimple(), task.GetTaskType());
                                    }

                                    // Movement Tasks
                                    ImGuiIV.SeparatorText("Movement Tasks");
                                    IVTask[] movementTasks = tasks.MovementTasks;
                                    for (int t = 0; t < movementTasks.Length; t++)
                                    {
                                        IVTask task = movementTasks[t];

                                        if (task != null)
                                            ImGuiIV.TextUnformatted("{0} - IsSimple: {1}, Type: {2}", t, task.IsSimple(), task.GetTaskType());
                                    }

                                    ImGuiIV.TreePop();
                                }
                            }

                            ImGuiIV.TreePop();
                        }
                    }

                    ImGuiIV.TreePop();
                }

                ImGuiIV.EndTabItem();
            }
        }
        private void CurrentPlayerPed(UIntPtr playerPedPtr)
        {
            if (playerPedPtr == UIntPtr.Zero)
                return;

            IVPed playerPed = IVPed.FromUIntPtr(playerPedPtr);

            if (ImGuiIV.BeginTabItem("CurrentPlayerPed"))
            {
                ImGuiIV.Text("PTR: {0}", playerPedPtr.ToUInt32().ToString("X"));

                if (ImGuiIV.TreeNode("PedFlags"))
                {
                    bool _f0 = playerPed.PedFlags._f0;      ImGuiIV.CheckBox("_f0", ref _f0);       playerPed.PedFlags._f0 = _f0;
                    bool _f1 = playerPed.PedFlags._f1;      ImGuiIV.CheckBox("_f1", ref _f1);       playerPed.PedFlags._f1 = _f1;
                    bool NoHeadshots = playerPed.PedFlags.NoHeadshots;      ImGuiIV.CheckBox("NoHeadshots", ref NoHeadshots);       playerPed.PedFlags.NoHeadshots = NoHeadshots;
                    bool _f3 = playerPed.PedFlags._f3;      ImGuiIV.CheckBox("_f3", ref _f3);       playerPed.PedFlags._f3 = _f3;
                    bool _f4 = playerPed.PedFlags._f4;      ImGuiIV.CheckBox("_f4", ref _f4);       playerPed.PedFlags._f4 = _f4;
                    bool _f5 = playerPed.PedFlags._f5;      ImGuiIV.CheckBox("_f5", ref _f5);       playerPed.PedFlags._f5 = _f5;
                    bool _f6 = playerPed.PedFlags._f6;      ImGuiIV.CheckBox("_f6", ref _f6);       playerPed.PedFlags._f6 = _f6;
                    bool _f7 = playerPed.PedFlags._f7;      ImGuiIV.CheckBox("_f7", ref _f7);       playerPed.PedFlags._f7 = _f7;
                    bool _f8 = playerPed.PedFlags._f8;      ImGuiIV.CheckBox("_f8", ref _f8);       playerPed.PedFlags._f8 = _f8;
                    bool _f9 = playerPed.PedFlags._f9;      ImGuiIV.CheckBox("_f9", ref _f9);       playerPed.PedFlags._f9 = _f9;
                    bool _fa = playerPed.PedFlags._fa;      ImGuiIV.CheckBox("_fa", ref _fa);       playerPed.PedFlags._fa = _fa;
                    bool _fb = playerPed.PedFlags._fb;      ImGuiIV.CheckBox("_fb", ref _fb);       playerPed.PedFlags._fb = _fb;
                    bool _fc = playerPed.PedFlags._fc;      ImGuiIV.CheckBox("_fc", ref _fc);       playerPed.PedFlags._fc = _fc;
                    bool _fd = playerPed.PedFlags._fd;      ImGuiIV.CheckBox("_fd", ref _fd);       playerPed.PedFlags._fd = _fd;
                    bool _fe = playerPed.PedFlags._fe;      ImGuiIV.CheckBox("_fe", ref _fe);       playerPed.PedFlags._fe = _fe;
                    bool _ff = playerPed.PedFlags._ff;      ImGuiIV.CheckBox("_ff", ref _ff);       playerPed.PedFlags._ff = _ff;
                    bool _f10 = playerPed.PedFlags._f10;    ImGuiIV.CheckBox("_f10", ref _f10);     playerPed.PedFlags._f10 = _f10;
                    bool _f11 = playerPed.PedFlags._f11;    ImGuiIV.CheckBox("_f11", ref _f11);     playerPed.PedFlags._f11 = _f11;
                    bool _f12 = playerPed.PedFlags._f12;    ImGuiIV.CheckBox("_f12", ref _f12);     playerPed.PedFlags._f12 = _f12;
                    bool _f13 = playerPed.PedFlags._f13;    ImGuiIV.CheckBox("_f13", ref _f13);     playerPed.PedFlags._f13 = _f13;
                    bool IsBleeding = playerPed.PedFlags.IsBleeding;    ImGuiIV.CheckBox("IsBleeding", ref IsBleeding);     playerPed.PedFlags.IsBleeding = IsBleeding;
                    bool _f15 = playerPed.PedFlags._f15;    ImGuiIV.CheckBox("_f15", ref _f15);     playerPed.PedFlags._f15 = _f15;
                    bool _f16 = playerPed.PedFlags._f16;    ImGuiIV.CheckBox("_f16", ref _f16);     playerPed.PedFlags._f16 = _f16;
                    bool _f17 = playerPed.PedFlags._f17;    ImGuiIV.CheckBox("_f17", ref _f17);     playerPed.PedFlags._f17 = _f17;
                    bool _f18 = playerPed.PedFlags._f18;    ImGuiIV.CheckBox("_f18", ref _f18);     playerPed.PedFlags._f18 = _f18;
                    bool _f19 = playerPed.PedFlags._f19;    ImGuiIV.CheckBox("_f19", ref _f19);     playerPed.PedFlags._f19 = _f19;
                    bool _f1a = playerPed.PedFlags._f1a;    ImGuiIV.CheckBox("_f1a", ref _f1a);     playerPed.PedFlags._f1a = _f1a;
                    bool _f1b = playerPed.PedFlags._f1b;    ImGuiIV.CheckBox("_f1b", ref _f1b);     playerPed.PedFlags._f1b = _f1b;
                    bool _f1c = playerPed.PedFlags._f1c;    ImGuiIV.CheckBox("_f1c", ref _f1c);     playerPed.PedFlags._f1c = _f1c;
                    bool _f1d = playerPed.PedFlags._f1d;    ImGuiIV.CheckBox("_f1d", ref _f1d);     playerPed.PedFlags._f1d = _f1d;
                    bool _f1e = playerPed.PedFlags._f1e;    ImGuiIV.CheckBox("_f1e", ref _f1e);     playerPed.PedFlags._f1e = _f1e;
                    bool _f1f = playerPed.PedFlags._f1f;    ImGuiIV.CheckBox("_f1f", ref _f1f);     playerPed.PedFlags._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("PedFlags2"))
                {
                    bool _f0 = playerPed.PedFlags2._f0; ImGuiIV.CheckBox("_f0", ref _f0); playerPed.PedFlags2._f0 = _f0;
                    bool _f1 = playerPed.PedFlags2._f1; ImGuiIV.CheckBox("_f1", ref _f1); playerPed.PedFlags2._f1 = _f1;
                    bool _f2 = playerPed.PedFlags2._f2; ImGuiIV.CheckBox("_f2", ref _f2); playerPed.PedFlags2._f2 = _f2;
                    bool IsWantedByPolice = playerPed.PedFlags2.IsWantedByPolice; ImGuiIV.CheckBox("IsWantedByPolice", ref IsWantedByPolice); playerPed.PedFlags2.IsWantedByPolice = IsWantedByPolice;
                    bool _f4 = playerPed.PedFlags2._f4; ImGuiIV.CheckBox("_f4", ref _f4); playerPed.PedFlags2._f4 = _f4;
                    bool IsDruggedUp = playerPed.PedFlags2.IsDruggedUp; ImGuiIV.CheckBox("IsDruggedUp", ref IsDruggedUp); playerPed.PedFlags2.IsDruggedUp = IsDruggedUp;
                    bool _f6 = playerPed.PedFlags2._f6; ImGuiIV.CheckBox("_f6", ref _f6); playerPed.PedFlags2._f6 = _f6;
                    bool _f7 = playerPed.PedFlags2._f7; ImGuiIV.CheckBox("_f7", ref _f7); playerPed.PedFlags2._f7 = _f7;
                    bool _f8 = playerPed.PedFlags2.WillFlyThroughWindscreen; ImGuiIV.CheckBox("WillFlyThroughWindscreen", ref _f8); playerPed.PedFlags2.WillFlyThroughWindscreen = _f8;
                    bool _f9 = playerPed.PedFlags2._f9; ImGuiIV.CheckBox("_f9", ref _f9); playerPed.PedFlags2._f9 = _f9;
                    bool _fa = playerPed.PedFlags2._fa; ImGuiIV.CheckBox("_fa", ref _fa); playerPed.PedFlags2._fa = _fa;
                    bool _fb = playerPed.PedFlags2._fb; ImGuiIV.CheckBox("_fb", ref _fb); playerPed.PedFlags2._fb = _fb;
                    bool _fc = playerPed.PedFlags2._fc; ImGuiIV.CheckBox("_fc", ref _fc); playerPed.PedFlags2._fc = _fc;
                    bool _fd = playerPed.PedFlags2._fd; ImGuiIV.CheckBox("_fd", ref _fd); playerPed.PedFlags2._fd = _fd;
                    bool _fe = playerPed.PedFlags2._fe; ImGuiIV.CheckBox("_fe", ref _fe); playerPed.PedFlags2._fe = _fe;
                    bool _ff = playerPed.PedFlags2._ff; ImGuiIV.CheckBox("_ff", ref _ff); playerPed.PedFlags2._ff = _ff;
                    bool _f10 = playerPed.PedFlags2._f10; ImGuiIV.CheckBox("_f10", ref _f10); playerPed.PedFlags2._f10 = _f10;
                    bool _f11 = playerPed.PedFlags2._f11; ImGuiIV.CheckBox("_f11", ref _f11); playerPed.PedFlags2._f11 = _f11;
                    bool _f12 = playerPed.PedFlags2._f12; ImGuiIV.CheckBox("_f12", ref _f12); playerPed.PedFlags2._f12 = _f12;
                    bool _f13 = playerPed.PedFlags2.IsEnemy; ImGuiIV.CheckBox("IsEnemy", ref _f13); playerPed.PedFlags2.IsEnemy = _f13;
                    bool _f14 = playerPed.PedFlags2._f14; ImGuiIV.CheckBox("_f14", ref _f14); playerPed.PedFlags2._f14 = _f14;
                    bool _f15 = playerPed.PedFlags2._f15; ImGuiIV.CheckBox("_f15", ref _f15); playerPed.PedFlags2._f15 = _f15;
                    bool _f16 = playerPed.PedFlags2._f16; ImGuiIV.CheckBox("_f16", ref _f16); playerPed.PedFlags2._f16 = _f16;
                    bool _f17 = playerPed.PedFlags2._f17; ImGuiIV.CheckBox("_f17", ref _f17); playerPed.PedFlags2._f17 = _f17;
                    bool _f18 = playerPed.PedFlags2._f18; ImGuiIV.CheckBox("_f18", ref _f18); playerPed.PedFlags2._f18 = _f18;
                    bool _f19 = playerPed.PedFlags2._f19; ImGuiIV.CheckBox("_f19", ref _f19); playerPed.PedFlags2._f19 = _f19;
                    bool _f1a = playerPed.PedFlags2._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); playerPed.PedFlags2._f1a = _f1a;
                    bool _f1b = playerPed.PedFlags2._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); playerPed.PedFlags2._f1b = _f1b;
                    bool _f1c = playerPed.PedFlags2._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); playerPed.PedFlags2._f1c = _f1c;
                    bool _f1d = playerPed.PedFlags2._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); playerPed.PedFlags2._f1d = _f1d;
                    bool _f1e = playerPed.PedFlags2._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); playerPed.PedFlags2._f1e = _f1e;
                    bool _f1f = playerPed.PedFlags2._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); playerPed.PedFlags2._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("PedFlags3"))
                {
                    bool _f0 = playerPed.PedFlags3._f0; ImGuiIV.CheckBox("_f0", ref _f0); playerPed.PedFlags3._f0 = _f0;
                    bool _f1 = playerPed.PedFlags3._f1; ImGuiIV.CheckBox("_f1", ref _f1); playerPed.PedFlags3._f1 = _f1;
                    bool _f2 = playerPed.PedFlags3._f2; ImGuiIV.CheckBox("_f2", ref _f2); playerPed.PedFlags3._f2 = _f2;
                    bool _f3 = playerPed.PedFlags3.InCar; ImGuiIV.CheckBox("InCar", ref _f3); playerPed.PedFlags3.InCar = _f3;
                    bool _f4 = playerPed.PedFlags3._f4; ImGuiIV.CheckBox("_f4", ref _f4); playerPed.PedFlags3._f4 = _f4;
                    bool _f5 = playerPed.PedFlags3._f5; ImGuiIV.CheckBox("_f5", ref _f5); playerPed.PedFlags3._f5 = _f5;
                    bool _f6 = playerPed.PedFlags3._f6; ImGuiIV.CheckBox("_f6", ref _f6); playerPed.PedFlags3._f6 = _f6;
                    bool _f7 = playerPed.PedFlags3._f7; ImGuiIV.CheckBox("_f7", ref _f7); playerPed.PedFlags3._f7 = _f7;
                    bool _f8 = playerPed.PedFlags3._f8; ImGuiIV.CheckBox("_f8", ref _f8); playerPed.PedFlags3._f8 = _f8;
                    bool _f9 = playerPed.PedFlags3._f9; ImGuiIV.CheckBox("_f9", ref _f9); playerPed.PedFlags3._f9 = _f9;
                    bool _fa = playerPed.PedFlags3._fa; ImGuiIV.CheckBox("_fa", ref _fa); playerPed.PedFlags3._fa = _fa;
                    bool _fb = playerPed.PedFlags3._fb; ImGuiIV.CheckBox("_fb", ref _fb); playerPed.PedFlags3._fb = _fb;
                    bool _fc = playerPed.PedFlags3._fc; ImGuiIV.CheckBox("_fc", ref _fc); playerPed.PedFlags3._fc = _fc;
                    bool _fd = playerPed.PedFlags3.InAir; ImGuiIV.CheckBox("InAir", ref _fd); playerPed.PedFlags3.InAir = _fd;
                    bool _fe = playerPed.PedFlags3._fe; ImGuiIV.CheckBox("_fe", ref _fe); playerPed.PedFlags3._fe = _fe;
                    bool _ff = playerPed.PedFlags3._ff; ImGuiIV.CheckBox("_ff", ref _ff); playerPed.PedFlags3._ff = _ff;
                    bool _f10 = playerPed.PedFlags3._f10; ImGuiIV.CheckBox("_f10", ref _f10); playerPed.PedFlags3._f10 = _f10;
                    bool _f11 = playerPed.PedFlags3._f11; ImGuiIV.CheckBox("_f11", ref _f11); playerPed.PedFlags3._f11 = _f11;
                    bool _f12 = playerPed.PedFlags3._f12; ImGuiIV.CheckBox("_f12", ref _f12); playerPed.PedFlags3._f12 = _f12;
                    bool _f13 = playerPed.PedFlags3._f13; ImGuiIV.CheckBox("_f13", ref _f13); playerPed.PedFlags3._f13 = _f13;
                    bool _f14 = playerPed.PedFlags3._f14; ImGuiIV.CheckBox("_f14", ref _f14); playerPed.PedFlags3._f14 = _f14;
                    bool _f15 = playerPed.PedFlags3._f15; ImGuiIV.CheckBox("_f15", ref _f15); playerPed.PedFlags3._f15 = _f15;
                    bool _f16 = playerPed.PedFlags3._f16; ImGuiIV.CheckBox("_f16", ref _f16); playerPed.PedFlags3._f16 = _f16;
                    bool _f17 = playerPed.PedFlags3._f17; ImGuiIV.CheckBox("_f17", ref _f17); playerPed.PedFlags3._f17 = _f17;
                    bool _f18 = playerPed.PedFlags3._f18; ImGuiIV.CheckBox("_f18", ref _f18); playerPed.PedFlags3._f18 = _f18;
                    bool _f19 = playerPed.PedFlags3._f19; ImGuiIV.CheckBox("_f19", ref _f19); playerPed.PedFlags3._f19 = _f19;
                    bool _f1a = playerPed.PedFlags3._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); playerPed.PedFlags3._f1a = _f1a;
                    bool _f1b = playerPed.PedFlags3._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); playerPed.PedFlags3._f1b = _f1b;
                    bool _f1c = playerPed.PedFlags3._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); playerPed.PedFlags3._f1c = _f1c;
                    bool _f1d = playerPed.PedFlags3._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); playerPed.PedFlags3._f1d = _f1d;
                    bool _f1e = playerPed.PedFlags3._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); playerPed.PedFlags3._f1e = _f1e;
                    bool _f1f = playerPed.PedFlags3._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); playerPed.PedFlags3._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("PedFlags4"))
                {
                    bool IsDrunk = playerPed.PedFlags4.IsDrunk; ImGuiIV.CheckBox("IsDrunk", ref IsDrunk); playerPed.PedFlags4.IsDrunk = IsDrunk;
                    bool _f1 = playerPed.PedFlags4._f1; ImGuiIV.CheckBox("_f1", ref _f1); playerPed.PedFlags4._f1 = _f1;
                    bool _f2 = playerPed.PedFlags4._f2; ImGuiIV.CheckBox("_f2", ref _f2); playerPed.PedFlags4._f2 = _f2;
                    bool _f3 = playerPed.PedFlags4._f3; ImGuiIV.CheckBox("_f3", ref _f3); playerPed.PedFlags4._f3 = _f3;
                    bool _f4 = playerPed.PedFlags4._f4; ImGuiIV.CheckBox("_f4", ref _f4); playerPed.PedFlags4._f4 = _f4;
                    bool _f5 = playerPed.PedFlags4._f5; ImGuiIV.CheckBox("_f5", ref _f5); playerPed.PedFlags4._f5 = _f5;
                    bool _f6 = playerPed.PedFlags4._f6; ImGuiIV.CheckBox("_f6", ref _f6); playerPed.PedFlags4._f6 = _f6;
                    bool _f7 = playerPed.PedFlags4._f7; ImGuiIV.CheckBox("_f7", ref _f7); playerPed.PedFlags4._f7 = _f7;
                    bool _f8 = playerPed.PedFlags4._f8; ImGuiIV.CheckBox("_f8", ref _f8); playerPed.PedFlags4._f8 = _f8;
                    bool _f9 = playerPed.PedFlags4._f9; ImGuiIV.CheckBox("_f9", ref _f9); playerPed.PedFlags4._f9 = _f9;
                    bool _fa = playerPed.PedFlags4._fa; ImGuiIV.CheckBox("_fa", ref _fa); playerPed.PedFlags4._fa = _fa;
                    bool _fb = playerPed.PedFlags4._fb; ImGuiIV.CheckBox("_fb", ref _fb); playerPed.PedFlags4._fb = _fb;
                    bool _fc = playerPed.PedFlags4._fc; ImGuiIV.CheckBox("_fc", ref _fc); playerPed.PedFlags4._fc = _fc;
                    bool _fd = playerPed.PedFlags4._fd; ImGuiIV.CheckBox("_fd", ref _fd); playerPed.PedFlags4._fd = _fd;
                    bool _fe = playerPed.PedFlags4._fe; ImGuiIV.CheckBox("_fe", ref _fe); playerPed.PedFlags4._fe = _fe;
                    bool _ff = playerPed.PedFlags4._ff; ImGuiIV.CheckBox("_ff", ref _ff); playerPed.PedFlags4._ff = _ff;
                    bool _f10 = playerPed.PedFlags4._f10; ImGuiIV.CheckBox("_f10", ref _f10); playerPed.PedFlags4._f10 = _f10;
                    bool _f11 = playerPed.PedFlags4._f11; ImGuiIV.CheckBox("_f11", ref _f11); playerPed.PedFlags4._f11 = _f11;
                    bool _f12 = playerPed.PedFlags4._f12; ImGuiIV.CheckBox("_f12", ref _f12); playerPed.PedFlags4._f12 = _f12;
                    bool _f13 = playerPed.PedFlags4._f13; ImGuiIV.CheckBox("_f13", ref _f13); playerPed.PedFlags4._f13 = _f13;
                    bool _f14 = playerPed.PedFlags4._f14; ImGuiIV.CheckBox("_f14", ref _f14); playerPed.PedFlags4._f14 = _f14;
                    bool _f15 = playerPed.PedFlags4._f15; ImGuiIV.CheckBox("_f15", ref _f15); playerPed.PedFlags4._f15 = _f15;
                    bool _f16 = playerPed.PedFlags4._f16; ImGuiIV.CheckBox("_f16", ref _f16); playerPed.PedFlags4._f16 = _f16;
                    bool _f17 = playerPed.PedFlags4._f17; ImGuiIV.CheckBox("_f17", ref _f17); playerPed.PedFlags4._f17 = _f17;
                    bool _f18 = playerPed.PedFlags4._f18; ImGuiIV.CheckBox("_f18", ref _f18); playerPed.PedFlags4._f18 = _f18;
                    bool _f19 = playerPed.PedFlags4._f19; ImGuiIV.CheckBox("_f19", ref _f19); playerPed.PedFlags4._f19 = _f19;
                    bool _f1a = playerPed.PedFlags4._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); playerPed.PedFlags4._f1a = _f1a;
                    bool _f1b = playerPed.PedFlags4._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); playerPed.PedFlags4._f1b = _f1b;
                    bool _f1c = playerPed.PedFlags4._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); playerPed.PedFlags4._f1c = _f1c;
                    bool _f1d = playerPed.PedFlags4._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); playerPed.PedFlags4._f1d = _f1d;
                    bool _f1e = playerPed.PedFlags4._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); playerPed.PedFlags4._f1e = _f1e;
                    bool _f1f = playerPed.PedFlags4._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); playerPed.PedFlags4._f1f = _f1f;

                    ImGuiIV.TreePop();
                }

                if (ImGuiIV.TreeNode("Tasks"))
                {
                    if (ImGuiIV.TreeNode("MovementTasks"))
                    {
                        IVTask[] tasks = playerPed.PedIntelligence.Tasks.MovementTasks;
                        for (int i = 0; i < tasks.Length; i++)
                        {
                            IVTask task = tasks[i];

                            if (task == null)
                                continue;

                            if (ImGuiIV.TreeNode(string.Format("Movement Task #{0}", i)))
                            {
                                ImGuiIV.TextUnformatted("IsSimple: {0}", task.IsSimple());
                                ImGuiIV.TextUnformatted("Type: {0} ({1})", task.GetTaskType(), (eTask)task.GetTaskType());
                                ImGuiIV.TreePop();
                            }
                        }

                        ImGuiIV.TreePop();
                    }
                    if (ImGuiIV.TreeNode("SecondaryTasks"))
                    {
                        IVTask[] tasks = playerPed.PedIntelligence.Tasks.SecondaryTasks;
                        for (int i = 0; i < tasks.Length; i++)
                        {
                            IVTask task = tasks[i];

                            if (task == null)
                                continue;

                            if (ImGuiIV.TreeNode(string.Format("Secondary Task #{0}", i)))
                            {
                                ImGuiIV.TextUnformatted("IsSimple: {0}", task.IsSimple());
                                ImGuiIV.TextUnformatted("Type: {0} ({1})", task.GetTaskType(), (eTask)task.GetTaskType());
                                ImGuiIV.TreePop();
                            }
                        }

                        ImGuiIV.TreePop();
                    }
                    if (ImGuiIV.TreeNode("PrimaryTasks"))
                    {
                        IVTask[] tasks = playerPed.PedIntelligence.Tasks.PrimaryTasks;
                        for (int i = 0; i < tasks.Length; i++)
                        {
                            IVTask task = tasks[i];

                            if (task == null)
                                continue;

                            if (ImGuiIV.TreeNode(string.Format("Primary Task #{0}", i)))
                            {
                                ImGuiIV.TextUnformatted("IsSimple: {0}", task.IsSimple());
                                ImGuiIV.TextUnformatted("Type: {0} ({1})", task.GetTaskType(), (eTask)task.GetTaskType());
                                ImGuiIV.TreePop();
                            }
                        }

                        ImGuiIV.TreePop();
                    }

                    ImGuiIV.TreePop();
                }

                ImGuiIV.EndTabItem();
            }
        }
        private void CurrentVehicleTab(UIntPtr playerPedPtr)
        {
            if (playerPedPtr == UIntPtr.Zero)
                return;

            IVPed playerPed = IVPed.FromUIntPtr(playerPedPtr);

            if (playerPed.GetVehicle() == UIntPtr.Zero)
                return;

            IVVehicle veh = IVVehicle.FromUIntPtr(playerPed.GetVehicle());

            if (ImGuiIV.BeginTabItem("CurrentVehicle"))
            {
                int vehicleHandle = veh.GetHandle();

                ImGuiIV.Text("Address: {0}", veh.GetUIntPtr());
                ImGuiIV.Text("Handle: {0}", vehicleHandle);

                ImGuiIV.Spacing();

                if (ImGuiIV.TreeNode("VehicleFlags"))
                {
                    bool _f0 = veh.VehicleFlags._f0; ImGuiIV.CheckBox("_f0", ref _f0); veh.VehicleFlags._f0 = _f0;
                    bool _f1 = veh.VehicleFlags._f1; ImGuiIV.CheckBox("_f1", ref _f1); veh.VehicleFlags._f1 = _f1;
                    bool _f2 = veh.VehicleFlags._f2; ImGuiIV.CheckBox("_f2", ref _f2); veh.VehicleFlags._f2 = _f2;
                    bool EngineOn = veh.VehicleFlags.EngineOn; ImGuiIV.CheckBox("EngineOn", ref EngineOn); veh.VehicleFlags.EngineOn = EngineOn;
                    bool EngineStarting = veh.VehicleFlags.EngineStarting; ImGuiIV.CheckBox("EngineStarting", ref EngineStarting); veh.VehicleFlags.EngineStarting = EngineStarting;
                    bool _f5 = veh.VehicleFlags._f5; ImGuiIV.CheckBox("_f5", ref _f5); veh.VehicleFlags._f5 = _f5;
                    bool _f6 = veh.VehicleFlags._f6; ImGuiIV.CheckBox("_f6", ref _f6); veh.VehicleFlags._f6 = _f6;
                    bool IsHandbrakeOn = veh.VehicleFlags.IsHandbrakeOn; ImGuiIV.CheckBox("IsHandbrakeOn", ref IsHandbrakeOn); veh.VehicleFlags.IsHandbrakeOn = IsHandbrakeOn;
                    bool LightsOn = veh.VehicleFlags.LightsOn; ImGuiIV.CheckBox("LightsOn", ref LightsOn); veh.VehicleFlags.LightsOn = LightsOn;
                    bool Freebies = veh.VehicleFlags.Freebies; ImGuiIV.CheckBox("Freebies", ref Freebies); veh.VehicleFlags.Freebies = Freebies;
                    bool _fa = veh.VehicleFlags._fa; ImGuiIV.CheckBox("_fa", ref _fa); veh.VehicleFlags._fa = _fa;
                    bool _fb = veh.VehicleFlags._fb; ImGuiIV.CheckBox("_fb", ref _fb); veh.VehicleFlags._fb = _fb;
                    bool BigVehicle = veh.VehicleFlags.BigVehicle; ImGuiIV.CheckBox("BigVehicle", ref BigVehicle); veh.VehicleFlags.BigVehicle = BigVehicle;
                    bool _fd = veh.VehicleFlags._fd; ImGuiIV.CheckBox("_fd", ref _fd); veh.VehicleFlags._fd = _fd;
                    bool _fe = veh.VehicleFlags._fe; ImGuiIV.CheckBox("_fe", ref _fe); veh.VehicleFlags._fe = _fe;
                    bool _ff = veh.VehicleFlags._ff; ImGuiIV.CheckBox("_ff", ref _ff); veh.VehicleFlags._ff = _ff;
                    bool TakesLessDamage = veh.VehicleFlags.TakesLessDamage; ImGuiIV.CheckBox("TakesLessDamage", ref TakesLessDamage); veh.VehicleFlags.TakesLessDamage = TakesLessDamage;
                    bool HasBeenOwnedByPlayer = veh.VehicleFlags.HasBeenOwnedByPlayer; ImGuiIV.CheckBox("HasBeenOwnedByPlayer", ref HasBeenOwnedByPlayer); veh.VehicleFlags.HasBeenOwnedByPlayer = HasBeenOwnedByPlayer;
                    bool NeedsToBeHotWired = veh.VehicleFlags.NeedsToBeHotWired; ImGuiIV.CheckBox("NeedsToBeHotWired", ref NeedsToBeHotWired); veh.VehicleFlags.NeedsToBeHotWired = NeedsToBeHotWired;
                    bool _f14 = veh.VehicleFlags._f14; ImGuiIV.CheckBox("_f14", ref _f14); veh.VehicleFlags._f14 = _f14;
                    bool _f15 = veh.VehicleFlags._f15; ImGuiIV.CheckBox("_f15", ref _f15); veh.VehicleFlags._f15 = _f15;
                    bool _f16 = veh.VehicleFlags._f16; ImGuiIV.CheckBox("_f16", ref _f16); veh.VehicleFlags._f16 = _f16;
                    bool _f17 = veh.VehicleFlags._f17; ImGuiIV.CheckBox("_f17", ref _f17); veh.VehicleFlags._f17 = _f17;
                    bool _f18 = veh.VehicleFlags._f18; ImGuiIV.CheckBox("_f18", ref _f18); veh.VehicleFlags._f18 = _f18;
                    bool PartOfConvoy = veh.VehicleFlags.PartOfConvoy; ImGuiIV.CheckBox("PartOfConvoy", ref PartOfConvoy); veh.VehicleFlags.PartOfConvoy = PartOfConvoy;
                    bool HeliStabiliser = veh.VehicleFlags.HeliStabiliser; ImGuiIV.CheckBox("HeliStabiliser", ref HeliStabiliser); veh.VehicleFlags.HeliStabiliser = HeliStabiliser;
                    bool _f1b = veh.VehicleFlags._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); veh.VehicleFlags._f1b = _f1b;
                    bool IsDead = veh.VehicleFlags.IsDead; ImGuiIV.CheckBox("IsDead", ref IsDead); veh.VehicleFlags.IsDead = IsDead;
                    bool CanBurstTyres = veh.VehicleFlags.CanBurstTyres; ImGuiIV.CheckBox("CanBurstTyres", ref CanBurstTyres); veh.VehicleFlags.CanBurstTyres = CanBurstTyres;
                    bool _f1d = veh.VehicleFlags._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); veh.VehicleFlags._f1d = _f1d;
                    bool _f1e = veh.VehicleFlags._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); veh.VehicleFlags._f1e = _f1e;
                    bool _f1f = veh.VehicleFlags._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); veh.VehicleFlags._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("VehicleFlags2"))
                {
                    bool _f0 = veh.VehicleFlags2._f0; ImGuiIV.CheckBox("_f0", ref _f0); veh.VehicleFlags2._f0 = _f0;
                    bool _f1 = veh.VehicleFlags2._f1; ImGuiIV.CheckBox("_f1", ref _f1); veh.VehicleFlags2._f1 = _f1;
                    bool _f2 = veh.VehicleFlags2._f2; ImGuiIV.CheckBox("_f2", ref _f2); veh.VehicleFlags2._f2 = _f2;
                    bool _f3 = veh.VehicleFlags2._f3; ImGuiIV.CheckBox("_f3", ref _f3); veh.VehicleFlags2._f3 = _f3;
                    bool _f4 = veh.VehicleFlags2._f4; ImGuiIV.CheckBox("_f4", ref _f4); veh.VehicleFlags2._f4 = _f4;
                    bool AlwaysCreateSkids = veh.VehicleFlags2.AlwaysCreateSkids; ImGuiIV.CheckBox("AlwaysCreateSkids", ref AlwaysCreateSkids); veh.VehicleFlags2.AlwaysCreateSkids = AlwaysCreateSkids;
                    bool CanBeTargetted = veh.VehicleFlags2.CanBeTargetted; ImGuiIV.CheckBox("CanBeTargetted", ref CanBeTargetted); veh.VehicleFlags2.CanBeTargetted = CanBeTargetted;
                    bool CanBeTargetedByHSmmissile = veh.VehicleFlags2.CanBeTargetedByHSmmissile; ImGuiIV.CheckBox("CanBeTargetedByHSmmissile", ref CanBeTargetedByHSmmissile); veh.VehicleFlags2.CanBeTargetedByHSmmissile = CanBeTargetedByHSmmissile;
                    bool LongLight = veh.VehicleFlags2.LongLight; ImGuiIV.CheckBox("LongLight", ref LongLight); veh.VehicleFlags2.LongLight = LongLight;
                    bool _fa = veh.VehicleFlags2._fa; ImGuiIV.CheckBox("_fa", ref _fa); veh.VehicleFlags2._fa = _fa;
                    bool _fb = veh.VehicleFlags2._fb; ImGuiIV.CheckBox("_fb", ref _fb); veh.VehicleFlags2._fb = _fb;
                    bool SirenSwitchedOn = veh.VehicleFlags2.SirenSwitchedOn; ImGuiIV.CheckBox("SirenSwitchedOn", ref SirenSwitchedOn); veh.VehicleFlags2.SirenSwitchedOn = SirenSwitchedOn;
                    bool SirenRelated = veh.VehicleFlags2.SirenRelated; ImGuiIV.CheckBox("SirenRelated", ref SirenRelated); veh.VehicleFlags2.SirenRelated = SirenRelated;
                    bool _fe = veh.VehicleFlags2._fe; ImGuiIV.CheckBox("_fe", ref _fe); veh.VehicleFlags2._fe = _fe;
                    bool _ff = veh.VehicleFlags2._ff; ImGuiIV.CheckBox("_ff", ref _ff); veh.VehicleFlags2._ff = _ff;
                    bool _f10 = veh.VehicleFlags2._f10; ImGuiIV.CheckBox("_f10", ref _f10); veh.VehicleFlags2._f10 = _f10;
                    bool _f11 = veh.VehicleFlags2._f11; ImGuiIV.CheckBox("_f11", ref _f11); veh.VehicleFlags2._f11 = _f11;
                    bool BikeRiderWillPutDownFootWhenStopped = veh.VehicleFlags2.BikeRiderWillPutDownFootWhenStopped; ImGuiIV.CheckBox("BikeRiderWillPutDownFootWhenStopped", ref BikeRiderWillPutDownFootWhenStopped); veh.VehicleFlags2.BikeRiderWillPutDownFootWhenStopped = BikeRiderWillPutDownFootWhenStopped;
                    bool ProvideCover = veh.VehicleFlags2.ProvideCover; ImGuiIV.CheckBox("ProvideCover", ref ProvideCover); veh.VehicleFlags2.ProvideCover = ProvideCover;
                    bool _f15 = veh.VehicleFlags2._f15; ImGuiIV.CheckBox("_f15", ref _f15); veh.VehicleFlags2._f15 = _f15;
                    bool _f16 = veh.VehicleFlags2._f16; ImGuiIV.CheckBox("_f16", ref _f16); veh.VehicleFlags2._f16 = _f16;
                    bool VehicleIsConsideredByPlayer = veh.VehicleFlags2.VehicleIsConsideredByPlayer; ImGuiIV.CheckBox("VehicleIsConsideredByPlayer", ref VehicleIsConsideredByPlayer); veh.VehicleFlags2.VehicleIsConsideredByPlayer = VehicleIsConsideredByPlayer;
                    bool PetrolTankWeakpoint = veh.VehicleFlags2.PetrolTankWeakpoint; ImGuiIV.CheckBox("PetrolTankWeakpoint", ref PetrolTankWeakpoint); veh.VehicleFlags2.PetrolTankWeakpoint = PetrolTankWeakpoint;
                    bool _f19 = veh.VehicleFlags2._f19; ImGuiIV.CheckBox("_f19", ref _f19); veh.VehicleFlags2._f19 = _f19;
                    bool CarBeenResprayed = veh.VehicleFlags2.CarBeenResprayed; ImGuiIV.CheckBox("CarBeenResprayed", ref CarBeenResprayed); veh.VehicleFlags2.CarBeenResprayed = CarBeenResprayed;
                    bool _f1b = veh.VehicleFlags2._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); veh.VehicleFlags2._f1b = _f1b;
                    bool _f1c = veh.VehicleFlags2._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); veh.VehicleFlags2._f1c = _f1c;
                    bool _f1d = veh.VehicleFlags2._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); veh.VehicleFlags2._f1d = _f1d;
                    bool _f1e = veh.VehicleFlags2._f1e; ImGuiIV.CheckBox("_f0", ref _f1e); veh.VehicleFlags2._f1e = _f1e;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("VehicleFlags3"))
                {
                    bool LeftIndicator = veh.VehicleFlags3.LeftIndicator; ImGuiIV.CheckBox("LeftIndicator", ref LeftIndicator); veh.VehicleFlags3.LeftIndicator = LeftIndicator;
                    bool RightIndicator = veh.VehicleFlags3.RightIndicator; ImGuiIV.CheckBox("RightIndicator", ref RightIndicator); veh.VehicleFlags3.RightIndicator = RightIndicator;
                    bool HazardLights = veh.VehicleFlags3.HazardLights; ImGuiIV.CheckBox("HazardLights", ref HazardLights); veh.VehicleFlags3.HazardLights = HazardLights;
                    bool IndicatorLights = veh.VehicleFlags3.IndicatorLights; ImGuiIV.CheckBox("IndicatorLights", ref IndicatorLights); veh.VehicleFlags3.IndicatorLights = IndicatorLights;
                    bool _f3 = veh.VehicleFlags3._f3; ImGuiIV.CheckBox("_f3", ref _f3); veh.VehicleFlags3._f3 = _f3;
                    bool InteriorLights = veh.VehicleFlags3.InteriorLights; ImGuiIV.CheckBox("InteriorLights", ref InteriorLights); veh.VehicleFlags3.InteriorLights = InteriorLights;
                    bool VehicleIsHot = veh.VehicleFlags3.VehicleIsHot; ImGuiIV.CheckBox("VehicleIsHot", ref VehicleIsHot); veh.VehicleFlags3.VehicleIsHot = VehicleIsHot;
                    bool _f6 = veh.VehicleFlags3._f6; ImGuiIV.CheckBox("_f6", ref _f6); veh.VehicleFlags3._f6 = _f6;
                    bool _f7 = veh.VehicleFlags3._f7; ImGuiIV.CheckBox("_f7", ref _f7); veh.VehicleFlags3._f7 = _f7;
                    bool _f8 = veh.VehicleFlags3._f8; ImGuiIV.CheckBox("_f8", ref _f8); veh.VehicleFlags3._f8 = _f8;
                    bool _f9 = veh.VehicleFlags3._f9; ImGuiIV.CheckBox("_f9", ref _f9); veh.VehicleFlags3._f9 = _f9;
                    bool Deleted = veh.VehicleFlags3.Deleted; ImGuiIV.CheckBox("Deleted", ref Deleted); veh.VehicleFlags3.Deleted = Deleted;
                    bool _fb = veh.VehicleFlags3._fb; ImGuiIV.CheckBox("_fb", ref _fb); veh.VehicleFlags3._fb = _fb;
                    bool TiresIsDestroyed = veh.VehicleFlags3.TiresIsDestroyed; ImGuiIV.CheckBox("TiresIsDestroyed", ref TiresIsDestroyed); veh.VehicleFlags3.TiresIsDestroyed = TiresIsDestroyed;
                    bool PretendOccupants = veh.VehicleFlags3.PretendOccupants; ImGuiIV.CheckBox("PretendOccupants", ref PretendOccupants); veh.VehicleFlags3.PretendOccupants = PretendOccupants;
                    bool _fe = veh.VehicleFlags3._fe; ImGuiIV.CheckBox("_fe", ref _fe); veh.VehicleFlags3._fe = _fe;
                    bool _ff = veh.VehicleFlags3._ff; ImGuiIV.CheckBox("_ff", ref _ff); veh.VehicleFlags3._ff = _ff;
                    bool _f10 = veh.VehicleFlags3._f10; ImGuiIV.CheckBox("_f10", ref _f10); veh.VehicleFlags3._f10 = _f10;
                    bool _f11 = veh.VehicleFlags3._f11; ImGuiIV.CheckBox("_f11", ref _f11); veh.VehicleFlags3._f11 = _f11;
                    bool _f12 = veh.VehicleFlags3._f12; ImGuiIV.CheckBox("_f12", ref _f12); veh.VehicleFlags3._f12 = _f12;
                    bool _f13 = veh.VehicleFlags3._f13; ImGuiIV.CheckBox("_f13", ref _f13); veh.VehicleFlags3._f13 = _f13;
                    bool _f14 = veh.VehicleFlags3._f14; ImGuiIV.CheckBox("_f14", ref _f14); veh.VehicleFlags3._f14 = _f14;
                    bool HaveSiren = veh.VehicleFlags3.HaveSiren; ImGuiIV.CheckBox("HaveSiren", ref HaveSiren); veh.VehicleFlags3.HaveSiren = HaveSiren;
                    bool PoliceFocusWillTrackCar = veh.VehicleFlags3.PoliceFocusWillTrackCar; ImGuiIV.CheckBox("PoliceFocusWillTrackCar", ref PoliceFocusWillTrackCar); veh.VehicleFlags3.PoliceFocusWillTrackCar = PoliceFocusWillTrackCar;
                    bool _f17 = veh.VehicleFlags3._f17; ImGuiIV.CheckBox("_f17", ref _f17); veh.VehicleFlags3._f17 = _f17;
                    bool _f18 = veh.VehicleFlags3._f18; ImGuiIV.CheckBox("_f18", ref _f18); veh.VehicleFlags3._f18 = _f18;
                    bool SetBlipThrottleRandomly = veh.VehicleFlags3.SetBlipThrottleRandomly; ImGuiIV.CheckBox("SetBlipThrottleRandomly", ref SetBlipThrottleRandomly); veh.VehicleFlags3.SetBlipThrottleRandomly = SetBlipThrottleRandomly;
                    bool _f1a = veh.VehicleFlags3._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); veh.VehicleFlags3._f1a = _f1a;
                    bool InCutscene = veh.VehicleFlags3.InCutscene; ImGuiIV.CheckBox("InCutscene", ref InCutscene); veh.VehicleFlags3.InCutscene = InCutscene;
                    bool _f1c = veh.VehicleFlags3._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); veh.VehicleFlags3._f1c = _f1c;
                    bool PoliceVehicle = veh.VehicleFlags3.PoliceVehicle; ImGuiIV.CheckBox("PoliceVehicle", ref PoliceVehicle); veh.VehicleFlags3.PoliceVehicle = PoliceVehicle;
                    bool EmergencyServicesVehicle = veh.VehicleFlags3.EmergencyServicesVehicle; ImGuiIV.CheckBox("EmergencyServicesVehicle", ref EmergencyServicesVehicle); veh.VehicleFlags3.EmergencyServicesVehicle = EmergencyServicesVehicle;
                    bool _f1f = veh.VehicleFlags3._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); veh.VehicleFlags3._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("VehicleFlags4"))
                {
                    bool _f0 = veh.VehicleFlags4._f0; ImGuiIV.CheckBox("_f0", ref _f0); veh.VehicleFlags4._f0 = _f0;
                    bool _f1 = veh.VehicleFlags4._f1; ImGuiIV.CheckBox("_f1", ref _f1); veh.VehicleFlags4._f1 = _f1;
                    bool CanBeVisiblyDamaged = veh.VehicleFlags4.CanBeVisiblyDamaged; ImGuiIV.CheckBox("CanBeVisiblyDamaged", ref CanBeVisiblyDamaged); veh.VehicleFlags4.CanBeVisiblyDamaged = CanBeVisiblyDamaged;
                    bool HasStrongAxles = veh.VehicleFlags4.HasStrongAxles; ImGuiIV.CheckBox("HasStrongAxles", ref HasStrongAxles); veh.VehicleFlags4.HasStrongAxles = HasStrongAxles;
                    bool _f4 = veh.VehicleFlags4._f4; ImGuiIV.CheckBox("_f4", ref _f4); veh.VehicleFlags4._f4 = _f4;
                    bool _f5 = veh.VehicleFlags4._f5; ImGuiIV.CheckBox("_f5", ref _f5); veh.VehicleFlags4._f5 = _f5;
                    bool _f6 = veh.VehicleFlags4._f6; ImGuiIV.CheckBox("_f6", ref _f6); veh.VehicleFlags4._f6 = _f6;
                    bool _f7 = veh.VehicleFlags4._f7; ImGuiIV.CheckBox("_f7", ref _f7); veh.VehicleFlags4._f7 = _f7;
                    bool _f8 = veh.VehicleFlags4._f8; ImGuiIV.CheckBox("_f8", ref _f8); veh.VehicleFlags4._f8 = _f8;
                    bool _f9 = veh.VehicleFlags4._f9; ImGuiIV.CheckBox("_f9", ref _f9); veh.VehicleFlags4._f9 = _f9;
                    bool Nitro = veh.VehicleFlags4.Nitro; ImGuiIV.CheckBox("Nitro", ref Nitro); veh.VehicleFlags4.Nitro = Nitro;
                    bool OldCarExhaustFX = veh.VehicleFlags4.OldCarExhaustFX; ImGuiIV.CheckBox("OldCarExhaustFX", ref OldCarExhaustFX); veh.VehicleFlags4.OldCarExhaustFX = OldCarExhaustFX;
                    bool _fc = veh.VehicleFlags4._fc; ImGuiIV.CheckBox("_fc", ref _fc); veh.VehicleFlags4._fc = _fc;
                    bool _fd = veh.VehicleFlags4._fd; ImGuiIV.CheckBox("_fd", ref _fd); veh.VehicleFlags4._fd = _fd;
                    bool _fe = veh.VehicleFlags4._fe; ImGuiIV.CheckBox("_fe", ref _fe); veh.VehicleFlags4._fe = _fe;
                    bool _ff = veh.VehicleFlags4._ff; ImGuiIV.CheckBox("_ff", ref _ff); veh.VehicleFlags4._ff = _ff;
                    bool _f10 = veh.VehicleFlags4._f10; ImGuiIV.CheckBox("_f10", ref _f10); veh.VehicleFlags4._f10 = _f10;
                    bool _f11 = veh.VehicleFlags4._f11; ImGuiIV.CheckBox("_f11", ref _f11); veh.VehicleFlags4._f11 = _f11;
                    bool _f12 = veh.VehicleFlags4._f12; ImGuiIV.CheckBox("_f12", ref _f12); veh.VehicleFlags4._f12 = _f12;
                    bool _f13 = veh.VehicleFlags4._f13; ImGuiIV.CheckBox("_f13", ref _f13); veh.VehicleFlags4._f13 = _f13;
                    bool _f14 = veh.VehicleFlags4._f14; ImGuiIV.CheckBox("_f14", ref _f14); veh.VehicleFlags4._f14 = _f14;
                    bool _f15 = veh.VehicleFlags4._f15; ImGuiIV.CheckBox("_f15", ref _f15); veh.VehicleFlags4._f15 = _f15;
                    bool _f16 = veh.VehicleFlags4._f16; ImGuiIV.CheckBox("_f16", ref _f16); veh.VehicleFlags4._f16 = _f16;
                    bool _f17 = veh.VehicleFlags4._f17; ImGuiIV.CheckBox("_f17", ref _f17); veh.VehicleFlags4._f17 = _f17;
                    bool _f18 = veh.VehicleFlags4._f18; ImGuiIV.CheckBox("_f18", ref _f18); veh.VehicleFlags4._f18 = _f18;
                    bool _f19 = veh.VehicleFlags4._f19; ImGuiIV.CheckBox("_f19", ref _f19); veh.VehicleFlags4._f19 = _f19;
                    bool _f1a = veh.VehicleFlags4._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); veh.VehicleFlags4._f1a = _f1a;
                    bool _f1b = veh.VehicleFlags4._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); veh.VehicleFlags4._f1b = _f1b;
                    bool _f1c = veh.VehicleFlags4._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); veh.VehicleFlags4._f1c = _f1c;
                    bool _f1d = veh.VehicleFlags4._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); veh.VehicleFlags4._f1d = _f1d;
                    bool _f1e = veh.VehicleFlags4._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); veh.VehicleFlags4._f1e = _f1e;
                    bool _f1f = veh.VehicleFlags4._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); veh.VehicleFlags4._f1f = _f1f;

                    ImGuiIV.TreePop();
                }

                ImGuiIV.EndTabItem();
            }
        }

        private void DummyPedFlagsTab()
        {
            if (dummyPed == null)
                return;

            if (ImGuiIV.BeginTabItem("DummyPedFlags"))
            {
                if (ImGuiIV.Button("Set as mission char"))
                {
                    SET_CHAR_AS_MISSION_CHAR(dummyPed.GetHandle());
                }
                if (ImGuiIV.Button("no longer needed"))
                {
                    MARK_CHAR_AS_NO_LONGER_NEEDED(dummyPed.GetHandle());
                }

                if (ImGuiIV.TreeNode("PedFlags"))
                {
                    bool _f0 = dummyPed.PedFlags._f0; ImGuiIV.CheckBox("_f0", ref _f0); dummyPed.PedFlags._f0 = _f0;
                    bool _f1 = dummyPed.PedFlags._f1; ImGuiIV.CheckBox("_f1", ref _f1); dummyPed.PedFlags._f1 = _f1;
                    bool NoHeadshots = dummyPed.PedFlags.NoHeadshots; ImGuiIV.CheckBox("NoHeadshots", ref NoHeadshots); dummyPed.PedFlags.NoHeadshots = NoHeadshots;
                    bool _f3 = dummyPed.PedFlags._f3; ImGuiIV.CheckBox("_f3", ref _f3); dummyPed.PedFlags._f3 = _f3;
                    bool _f4 = dummyPed.PedFlags._f4; ImGuiIV.CheckBox("_f4", ref _f4); dummyPed.PedFlags._f4 = _f4;
                    bool _f5 = dummyPed.PedFlags._f5; ImGuiIV.CheckBox("_f5", ref _f5); dummyPed.PedFlags._f5 = _f5;
                    bool _f6 = dummyPed.PedFlags._f6; ImGuiIV.CheckBox("_f6", ref _f6); dummyPed.PedFlags._f6 = _f6;
                    bool _f7 = dummyPed.PedFlags._f7; ImGuiIV.CheckBox("_f7", ref _f7); dummyPed.PedFlags._f7 = _f7;
                    bool _f8 = dummyPed.PedFlags._f8; ImGuiIV.CheckBox("_f8", ref _f8); dummyPed.PedFlags._f8 = _f8;
                    bool _f9 = dummyPed.PedFlags._f9; ImGuiIV.CheckBox("_f9", ref _f9); dummyPed.PedFlags._f9 = _f9;
                    bool _fa = dummyPed.PedFlags._fa; ImGuiIV.CheckBox("_fa", ref _fa); dummyPed.PedFlags._fa = _fa;
                    bool _fb = dummyPed.PedFlags._fb; ImGuiIV.CheckBox("_fb", ref _fb); dummyPed.PedFlags._fb = _fb;
                    bool _fc = dummyPed.PedFlags._fc; ImGuiIV.CheckBox("_fc", ref _fc); dummyPed.PedFlags._fc = _fc;
                    bool _fd = dummyPed.PedFlags._fd; ImGuiIV.CheckBox("_fd", ref _fd); dummyPed.PedFlags._fd = _fd;
                    bool _fe = dummyPed.PedFlags._fe; ImGuiIV.CheckBox("_fe", ref _fe); dummyPed.PedFlags._fe = _fe;
                    bool _ff = dummyPed.PedFlags._ff; ImGuiIV.CheckBox("_ff", ref _ff); dummyPed.PedFlags._ff = _ff;
                    bool _f10 = dummyPed.PedFlags._f10; ImGuiIV.CheckBox("_f10", ref _f10); dummyPed.PedFlags._f10 = _f10;
                    bool _f11 = dummyPed.PedFlags._f11; ImGuiIV.CheckBox("_f11", ref _f11); dummyPed.PedFlags._f11 = _f11;
                    bool _f12 = dummyPed.PedFlags._f12; ImGuiIV.CheckBox("_f12", ref _f12); dummyPed.PedFlags._f12 = _f12;
                    bool _f13 = dummyPed.PedFlags._f13; ImGuiIV.CheckBox("_f13", ref _f13); dummyPed.PedFlags._f13 = _f13;
                    bool IsBleeding = dummyPed.PedFlags.IsBleeding; ImGuiIV.CheckBox("IsBleeding", ref IsBleeding); dummyPed.PedFlags.IsBleeding = IsBleeding;
                    bool _f15 = dummyPed.PedFlags._f15; ImGuiIV.CheckBox("_f15", ref _f15); dummyPed.PedFlags._f15 = _f15;
                    bool _f16 = dummyPed.PedFlags._f16; ImGuiIV.CheckBox("_f16", ref _f16); dummyPed.PedFlags._f16 = _f16;
                    bool _f17 = dummyPed.PedFlags._f17; ImGuiIV.CheckBox("_f17", ref _f17); dummyPed.PedFlags._f17 = _f17;
                    bool _f18 = dummyPed.PedFlags._f18; ImGuiIV.CheckBox("_f18", ref _f18); dummyPed.PedFlags._f18 = _f18;
                    bool _f19 = dummyPed.PedFlags._f19; ImGuiIV.CheckBox("_f19", ref _f19); dummyPed.PedFlags._f19 = _f19;
                    bool _f1a = dummyPed.PedFlags._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); dummyPed.PedFlags._f1a = _f1a;
                    bool _f1b = dummyPed.PedFlags._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); dummyPed.PedFlags._f1b = _f1b;
                    bool _f1c = dummyPed.PedFlags._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); dummyPed.PedFlags._f1c = _f1c;
                    bool _f1d = dummyPed.PedFlags._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); dummyPed.PedFlags._f1d = _f1d;
                    bool _f1e = dummyPed.PedFlags._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); dummyPed.PedFlags._f1e = _f1e;
                    bool _f1f = dummyPed.PedFlags._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); dummyPed.PedFlags._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("PedFlags2"))
                {
                    bool _f0 = dummyPed.PedFlags2._f0; ImGuiIV.CheckBox("_f0", ref _f0); dummyPed.PedFlags2._f0 = _f0;
                    bool _f1 = dummyPed.PedFlags2._f1; ImGuiIV.CheckBox("_f1", ref _f1); dummyPed.PedFlags2._f1 = _f1;
                    bool _f2 = dummyPed.PedFlags2._f2; ImGuiIV.CheckBox("_f2", ref _f2); dummyPed.PedFlags2._f2 = _f2;
                    bool IsWantedByPolice = dummyPed.PedFlags2.IsWantedByPolice; ImGuiIV.CheckBox("IsWantedByPolice", ref IsWantedByPolice); dummyPed.PedFlags2.IsWantedByPolice = IsWantedByPolice;
                    bool _f4 = dummyPed.PedFlags2._f4; ImGuiIV.CheckBox("_f4", ref _f4); dummyPed.PedFlags2._f4 = _f4;
                    bool IsDruggedUp = dummyPed.PedFlags2.IsDruggedUp; ImGuiIV.CheckBox("IsDruggedUp", ref IsDruggedUp); dummyPed.PedFlags2.IsDruggedUp = IsDruggedUp;
                    bool _f6 = dummyPed.PedFlags2._f6; ImGuiIV.CheckBox("_f6", ref _f6); dummyPed.PedFlags2._f6 = _f6;
                    bool _f7 = dummyPed.PedFlags2._f7; ImGuiIV.CheckBox("_f7", ref _f7); dummyPed.PedFlags2._f7 = _f7;
                    bool _f8 = dummyPed.PedFlags2.WillFlyThroughWindscreen; ImGuiIV.CheckBox("WillFlyThroughWindscreen", ref _f8); dummyPed.PedFlags2.WillFlyThroughWindscreen = _f8;
                    bool _f9 = dummyPed.PedFlags2._f9; ImGuiIV.CheckBox("_f9", ref _f9); dummyPed.PedFlags2._f9 = _f9;
                    bool _fa = dummyPed.PedFlags2._fa; ImGuiIV.CheckBox("_fa", ref _fa); dummyPed.PedFlags2._fa = _fa;
                    bool _fb = dummyPed.PedFlags2._fb; ImGuiIV.CheckBox("_fb", ref _fb); dummyPed.PedFlags2._fb = _fb;
                    bool _fc = dummyPed.PedFlags2._fc; ImGuiIV.CheckBox("_fc", ref _fc); dummyPed.PedFlags2._fc = _fc;
                    bool _fd = dummyPed.PedFlags2._fd; ImGuiIV.CheckBox("_fd", ref _fd); dummyPed.PedFlags2._fd = _fd;
                    bool _fe = dummyPed.PedFlags2._fe; ImGuiIV.CheckBox("_fe", ref _fe); dummyPed.PedFlags2._fe = _fe;
                    bool _ff = dummyPed.PedFlags2._ff; ImGuiIV.CheckBox("_ff", ref _ff); dummyPed.PedFlags2._ff = _ff;
                    bool _f10 = dummyPed.PedFlags2._f10; ImGuiIV.CheckBox("_f10", ref _f10); dummyPed.PedFlags2._f10 = _f10;
                    bool _f11 = dummyPed.PedFlags2._f11; ImGuiIV.CheckBox("_f11", ref _f11); dummyPed.PedFlags2._f11 = _f11;
                    bool _f12 = dummyPed.PedFlags2._f12; ImGuiIV.CheckBox("_f12", ref _f12); dummyPed.PedFlags2._f12 = _f12;
                    bool _f13 = dummyPed.PedFlags2.IsEnemy; ImGuiIV.CheckBox("IsEnemy", ref _f13); dummyPed.PedFlags2.IsEnemy = _f13;
                    bool _f14 = dummyPed.PedFlags2._f14; ImGuiIV.CheckBox("_f14", ref _f14); dummyPed.PedFlags2._f14 = _f14;
                    bool _f15 = dummyPed.PedFlags2._f15; ImGuiIV.CheckBox("_f15", ref _f15); dummyPed.PedFlags2._f15 = _f15;
                    bool _f16 = dummyPed.PedFlags2._f16; ImGuiIV.CheckBox("_f16", ref _f16); dummyPed.PedFlags2._f16 = _f16;
                    bool _f17 = dummyPed.PedFlags2._f17; ImGuiIV.CheckBox("_f17", ref _f17); dummyPed.PedFlags2._f17 = _f17;
                    bool _f18 = dummyPed.PedFlags2._f18; ImGuiIV.CheckBox("_f18", ref _f18); dummyPed.PedFlags2._f18 = _f18;
                    bool _f19 = dummyPed.PedFlags2._f19; ImGuiIV.CheckBox("_f19", ref _f19); dummyPed.PedFlags2._f19 = _f19;
                    bool _f1a = dummyPed.PedFlags2._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); dummyPed.PedFlags2._f1a = _f1a;
                    bool _f1b = dummyPed.PedFlags2._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); dummyPed.PedFlags2._f1b = _f1b;
                    bool _f1c = dummyPed.PedFlags2._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); dummyPed.PedFlags2._f1c = _f1c;
                    bool _f1d = dummyPed.PedFlags2._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); dummyPed.PedFlags2._f1d = _f1d;
                    bool _f1e = dummyPed.PedFlags2._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); dummyPed.PedFlags2._f1e = _f1e;
                    bool _f1f = dummyPed.PedFlags2._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); dummyPed.PedFlags2._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("PedFlags3"))
                {
                    bool _f0 = dummyPed.PedFlags3._f0; ImGuiIV.CheckBox("_f0", ref _f0); dummyPed.PedFlags3._f0 = _f0;
                    bool _f1 = dummyPed.PedFlags3._f1; ImGuiIV.CheckBox("_f1", ref _f1); dummyPed.PedFlags3._f1 = _f1;
                    bool _f2 = dummyPed.PedFlags3._f2; ImGuiIV.CheckBox("_f2", ref _f2); dummyPed.PedFlags3._f2 = _f2;
                    bool _f3 = dummyPed.PedFlags3.InCar; ImGuiIV.CheckBox("InCar", ref _f3); dummyPed.PedFlags3.InCar = _f3;
                    bool _f4 = dummyPed.PedFlags3._f4; ImGuiIV.CheckBox("_f4", ref _f4); dummyPed.PedFlags3._f4 = _f4;
                    bool _f5 = dummyPed.PedFlags3._f5; ImGuiIV.CheckBox("_f5", ref _f5); dummyPed.PedFlags3._f5 = _f5;
                    bool _f6 = dummyPed.PedFlags3._f6; ImGuiIV.CheckBox("_f6", ref _f6); dummyPed.PedFlags3._f6 = _f6;
                    bool _f7 = dummyPed.PedFlags3._f7; ImGuiIV.CheckBox("_f7", ref _f7); dummyPed.PedFlags3._f7 = _f7;
                    bool _f8 = dummyPed.PedFlags3._f8; ImGuiIV.CheckBox("_f8", ref _f8); dummyPed.PedFlags3._f8 = _f8;
                    bool _f9 = dummyPed.PedFlags3._f9; ImGuiIV.CheckBox("_f9", ref _f9); dummyPed.PedFlags3._f9 = _f9;
                    bool _fa = dummyPed.PedFlags3._fa; ImGuiIV.CheckBox("_fa", ref _fa); dummyPed.PedFlags3._fa = _fa;
                    bool _fb = dummyPed.PedFlags3._fb; ImGuiIV.CheckBox("_fb", ref _fb); dummyPed.PedFlags3._fb = _fb;
                    bool _fc = dummyPed.PedFlags3._fc; ImGuiIV.CheckBox("_fc", ref _fc); dummyPed.PedFlags3._fc = _fc;
                    bool _fd = dummyPed.PedFlags3.InAir; ImGuiIV.CheckBox("InAir", ref _fd); dummyPed.PedFlags3.InAir = _fd;
                    bool _fe = dummyPed.PedFlags3._fe; ImGuiIV.CheckBox("_fe", ref _fe); dummyPed.PedFlags3._fe = _fe;
                    bool _ff = dummyPed.PedFlags3._ff; ImGuiIV.CheckBox("_ff", ref _ff); dummyPed.PedFlags3._ff = _ff;
                    bool _f10 = dummyPed.PedFlags3._f10; ImGuiIV.CheckBox("_f10", ref _f10); dummyPed.PedFlags3._f10 = _f10;
                    bool _f11 = dummyPed.PedFlags3._f11; ImGuiIV.CheckBox("_f11", ref _f11); dummyPed.PedFlags3._f11 = _f11;
                    bool _f12 = dummyPed.PedFlags3._f12; ImGuiIV.CheckBox("_f12", ref _f12); dummyPed.PedFlags3._f12 = _f12;
                    bool _f13 = dummyPed.PedFlags3._f13; ImGuiIV.CheckBox("_f13", ref _f13); dummyPed.PedFlags3._f13 = _f13;
                    bool _f14 = dummyPed.PedFlags3._f14; ImGuiIV.CheckBox("_f14", ref _f14); dummyPed.PedFlags3._f14 = _f14;
                    bool _f15 = dummyPed.PedFlags3._f15; ImGuiIV.CheckBox("_f15", ref _f15); dummyPed.PedFlags3._f15 = _f15;
                    bool _f16 = dummyPed.PedFlags3._f16; ImGuiIV.CheckBox("_f16", ref _f16); dummyPed.PedFlags3._f16 = _f16;
                    bool _f17 = dummyPed.PedFlags3._f17; ImGuiIV.CheckBox("_f17", ref _f17); dummyPed.PedFlags3._f17 = _f17;
                    bool _f18 = dummyPed.PedFlags3._f18; ImGuiIV.CheckBox("_f18", ref _f18); dummyPed.PedFlags3._f18 = _f18;
                    bool _f19 = dummyPed.PedFlags3._f19; ImGuiIV.CheckBox("_f19", ref _f19); dummyPed.PedFlags3._f19 = _f19;
                    bool _f1a = dummyPed.PedFlags3._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); dummyPed.PedFlags3._f1a = _f1a;
                    bool _f1b = dummyPed.PedFlags3._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); dummyPed.PedFlags3._f1b = _f1b;
                    bool _f1c = dummyPed.PedFlags3._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); dummyPed.PedFlags3._f1c = _f1c;
                    bool _f1d = dummyPed.PedFlags3._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); dummyPed.PedFlags3._f1d = _f1d;
                    bool _f1e = dummyPed.PedFlags3._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); dummyPed.PedFlags3._f1e = _f1e;
                    bool _f1f = dummyPed.PedFlags3._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); dummyPed.PedFlags3._f1f = _f1f;

                    ImGuiIV.TreePop();
                }
                if (ImGuiIV.TreeNode("PedFlags4"))
                {
                    bool IsDrunk = dummyPed.PedFlags4.IsDrunk; ImGuiIV.CheckBox("IsDrunk", ref IsDrunk); dummyPed.PedFlags4.IsDrunk = IsDrunk;
                    bool _f1 = dummyPed.PedFlags4._f1; ImGuiIV.CheckBox("_f1", ref _f1); dummyPed.PedFlags4._f1 = _f1;
                    bool _f2 = dummyPed.PedFlags4._f2; ImGuiIV.CheckBox("_f2", ref _f2); dummyPed.PedFlags4._f2 = _f2;
                    bool _f3 = dummyPed.PedFlags4._f3; ImGuiIV.CheckBox("_f3", ref _f3); dummyPed.PedFlags4._f3 = _f3;
                    bool _f4 = dummyPed.PedFlags4._f4; ImGuiIV.CheckBox("_f4", ref _f4); dummyPed.PedFlags4._f4 = _f4;
                    bool _f5 = dummyPed.PedFlags4._f5; ImGuiIV.CheckBox("_f5", ref _f5); dummyPed.PedFlags4._f5 = _f5;
                    bool _f6 = dummyPed.PedFlags4._f6; ImGuiIV.CheckBox("_f6", ref _f6); dummyPed.PedFlags4._f6 = _f6;
                    bool _f7 = dummyPed.PedFlags4._f7; ImGuiIV.CheckBox("_f7", ref _f7); dummyPed.PedFlags4._f7 = _f7;
                    bool _f8 = dummyPed.PedFlags4._f8; ImGuiIV.CheckBox("_f8", ref _f8); dummyPed.PedFlags4._f8 = _f8;
                    bool _f9 = dummyPed.PedFlags4._f9; ImGuiIV.CheckBox("_f9", ref _f9); dummyPed.PedFlags4._f9 = _f9;
                    bool _fa = dummyPed.PedFlags4._fa; ImGuiIV.CheckBox("_fa", ref _fa); dummyPed.PedFlags4._fa = _fa;
                    bool _fb = dummyPed.PedFlags4._fb; ImGuiIV.CheckBox("_fb", ref _fb); dummyPed.PedFlags4._fb = _fb;
                    bool _fc = dummyPed.PedFlags4._fc; ImGuiIV.CheckBox("_fc", ref _fc); dummyPed.PedFlags4._fc = _fc;
                    bool _fd = dummyPed.PedFlags4._fd; ImGuiIV.CheckBox("_fd", ref _fd); dummyPed.PedFlags4._fd = _fd;
                    bool _fe = dummyPed.PedFlags4._fe; ImGuiIV.CheckBox("_fe", ref _fe); dummyPed.PedFlags4._fe = _fe;
                    bool _ff = dummyPed.PedFlags4._ff; ImGuiIV.CheckBox("_ff", ref _ff); dummyPed.PedFlags4._ff = _ff;
                    bool _f10 = dummyPed.PedFlags4._f10; ImGuiIV.CheckBox("_f10", ref _f10); dummyPed.PedFlags4._f10 = _f10;
                    bool _f11 = dummyPed.PedFlags4._f11; ImGuiIV.CheckBox("_f11", ref _f11); dummyPed.PedFlags4._f11 = _f11;
                    bool _f12 = dummyPed.PedFlags4._f12; ImGuiIV.CheckBox("_f12", ref _f12); dummyPed.PedFlags4._f12 = _f12;
                    bool _f13 = dummyPed.PedFlags4._f13; ImGuiIV.CheckBox("_f13", ref _f13); dummyPed.PedFlags4._f13 = _f13;
                    bool _f14 = dummyPed.PedFlags4._f14; ImGuiIV.CheckBox("_f14", ref _f14); dummyPed.PedFlags4._f14 = _f14;
                    bool _f15 = dummyPed.PedFlags4._f15; ImGuiIV.CheckBox("_f15", ref _f15); dummyPed.PedFlags4._f15 = _f15;
                    bool _f16 = dummyPed.PedFlags4._f16; ImGuiIV.CheckBox("_f16", ref _f16); dummyPed.PedFlags4._f16 = _f16;
                    bool _f17 = dummyPed.PedFlags4._f17; ImGuiIV.CheckBox("_f17", ref _f17); dummyPed.PedFlags4._f17 = _f17;
                    bool _f18 = dummyPed.PedFlags4._f18; ImGuiIV.CheckBox("_f18", ref _f18); dummyPed.PedFlags4._f18 = _f18;
                    bool _f19 = dummyPed.PedFlags4._f19; ImGuiIV.CheckBox("_f19", ref _f19); dummyPed.PedFlags4._f19 = _f19;
                    bool _f1a = dummyPed.PedFlags4._f1a; ImGuiIV.CheckBox("_f1a", ref _f1a); dummyPed.PedFlags4._f1a = _f1a;
                    bool _f1b = dummyPed.PedFlags4._f1b; ImGuiIV.CheckBox("_f1b", ref _f1b); dummyPed.PedFlags4._f1b = _f1b;
                    bool _f1c = dummyPed.PedFlags4._f1c; ImGuiIV.CheckBox("_f1c", ref _f1c); dummyPed.PedFlags4._f1c = _f1c;
                    bool _f1d = dummyPed.PedFlags4._f1d; ImGuiIV.CheckBox("_f1d", ref _f1d); dummyPed.PedFlags4._f1d = _f1d;
                    bool _f1e = dummyPed.PedFlags4._f1e; ImGuiIV.CheckBox("_f1e", ref _f1e); dummyPed.PedFlags4._f1e = _f1e;
                    bool _f1f = dummyPed.PedFlags4._f1f; ImGuiIV.CheckBox("_f1f", ref _f1f); dummyPed.PedFlags4._f1f = _f1f;

                    ImGuiIV.TreePop();
                }

                if (ImGuiIV.TreeNode("Tasks"))
                {
                    if (ImGuiIV.TreeNode("MovementTasks"))
                    {
                        IVTask[] tasks = dummyPed.PedIntelligence.Tasks.MovementTasks;
                        for (int i = 0; i < tasks.Length; i++)
                        {
                            IVTask task = tasks[i];

                            if (task == null)
                                continue;

                            if (ImGuiIV.TreeNode(string.Format("Movement Task #{0}", i)))
                            {
                                ImGuiIV.TextUnformatted("IsSimple: {0}", task.IsSimple());
                                ImGuiIV.TextUnformatted("Type: {0} ({1})", task.GetTaskType(), (eTask)task.GetTaskType());
                                ImGuiIV.TreePop();
                            }
                        }

                        ImGuiIV.TreePop();
                    }
                    if (ImGuiIV.TreeNode("SecondaryTasks"))
                    {
                        IVTask[] tasks = dummyPed.PedIntelligence.Tasks.SecondaryTasks;
                        for (int i = 0; i < tasks.Length; i++)
                        {
                            IVTask task = tasks[i];

                            if (task == null)
                                continue;

                            if (ImGuiIV.TreeNode(string.Format("Secondary Task #{0}", i)))
                            {
                                ImGuiIV.TextUnformatted("IsSimple: {0}", task.IsSimple());
                                ImGuiIV.TextUnformatted("Type: {0} ({1})", task.GetTaskType(), (eTask)task.GetTaskType());
                                ImGuiIV.TreePop();
                            }
                        }

                        ImGuiIV.TreePop();
                    }
                    if (ImGuiIV.TreeNode("PrimaryTasks"))
                    {
                        IVTask[] tasks = dummyPed.PedIntelligence.Tasks.PrimaryTasks;
                        for (int i = 0; i < tasks.Length; i++)
                        {
                            IVTask task = tasks[i];

                            if (task == null)
                                continue;

                            if (ImGuiIV.TreeNode(string.Format("Primary Task #{0}", i)))
                            {
                                ImGuiIV.TextUnformatted("IsSimple: {0}", task.IsSimple());
                                ImGuiIV.TextUnformatted("Type: {0} ({1})", task.GetTaskType(), (eTask)task.GetTaskType());
                                ImGuiIV.TreePop();
                            }
                        }

                        ImGuiIV.TreePop();
                    }

                    ImGuiIV.TreePop();
                }

                ImGuiIV.EndTabItem();
            }
        }

        private void ImgFilesTest()
        {
            if (ImGuiIV.BeginTabItem("ImgFile"))
            {
                for (int i = 0; i < 255; i++)
                {
                    int handle = IVCDStream.GetImageFileHandle(i);

                    if (ImGuiIV.TreeNode(string.Format("{0}##ImgFile", i)))
                    {
                        ImGuiIV.TextUnformatted("Handle: {0}", handle);

                        ImGuiIV.TreePop();
                    }
                }

                ImGuiIV.EndTabItem();
            }
        }
        private void FiFileTest()
        {
        }
        private void HexEditorTest()
        {
            if (ImGuiIV.BeginTabItem("HexEditor"))
            {
                hexEditorState.Bytes = ImGuiIV.GetIO().ImGuiIOPtr;
                hexEditorState.MaxBytes = Marshal.SizeOf<ImGuiIV_IO>() + 0x1000;

                ImGuiIV.BeginHexEditor("test", hexEditorState);
                ImGuiIV.EndHexEditor();

                ImGuiIV.EndTabItem();
            }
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

        private Vector2 values = new Vector2(1337f, 1500f);

        int tickThreadId;
        int renderThreadId;
        int processCameraThreadId;
        int processVehicleThreadId;

        public bool ShowPickups;
        public float ShowPickupsAtDistance = 50f;
        private void ShowPickupsInWorld(ImGuiIV_DrawingContext ctx)
        {
            IVPickup[] arr = IVPickups.Pickups;

            for (int i = 0; i < arr.Length; i++)
            {
                IVPickup pickup = arr[i];

                // Check distance
                if (Vector3.Distance(playerPos, pickup.Position) > ShowPickupsAtDistance)
                    continue;

                Vector2 screenPos = NativeDrawing.CoordToScreen(pickup.Position);

                ImGuiIV.SetNextWindowPos(screenPos);
                if (ImGuiIV.Begin(string.Format("Pickup {0}", i), eImGuiWindowFlags.AlwaysAutoResize, eImGuiWindowFlagsEx.NoMouseEnable))
                {
                    if (ImGuiIV.Button("Destroy"))
                    {
                        IVGame.Console.PrintWarning(string.Format("Pickup {0} Destroy returned: {1} (MemAddr: {2})", i, pickup.Destroy(), pickup.GetUIntPtr()));
                        ImGuiIV.End();
                        continue;
                    }

                    ImGuiIV.TextColored(Color.Yellow, "MemAddr: {0}", pickup.GetUIntPtr().ToUInt32().ToString("X"));

                    pickup.field_0 = 69;

                    ImGuiIV.TextUnformatted("field_0: {0}", pickup.field_0);
                    ImGuiIV.TextUnformatted("WorldObject: {0}", pickup.WorldObject);
                    ImGuiIV.TextUnformatted("field_8: {0}", pickup.field_8);
                    ImGuiIV.TextUnformatted("RoomKey: {0}", pickup.RoomKey);
                    ImGuiIV.TextUnformatted("Blip: {0}", pickup.Blip);
                    ImGuiIV.TextUnformatted("Position: {0}", pickup.Position);
                    ImGuiIV.TextUnformatted("Type: {0} ({1})", pickup.Type, (ePickupType)pickup.Type);

                    byte type = IVPickups.GetTypeOfPickup(i);
                    ImGuiIV.TextUnformatted("Type (Gotten from function): {0} ({1})", type, (ePickupType)type);

                    ImGuiIV.End();
                }
            }
        }

        public float Alpha = 50f;
        private bool wasOnMission;
        private bool completedMission;
        private bool failedMission;

        private int storedPassedMissions;
        private int storedFailedMissions;

        private static object animsListLockObj = new object();
        List<AnimDetails> anims;
        private void Main_OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            ImGuiTest();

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

            if (completedMission)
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

            if (ShowPickups)
                ShowPickupsInWorld(ctx);

            renderThreadId = Thread.CurrentThread.ManagedThreadId;

            if (MainMenuOpen)
                MainMenu(devicePtr, ctx);

            if (!EnableTestImGuiDraw)
                return;

            ImGuiIV.Begin("Timeline Test Script");

            ImGuiIV.Text("tickThreadId: {0}", tickThreadId);
            ImGuiIV.Text("renderThreadId: {0}", renderThreadId);
            ImGuiIV.Text("processCameraThreadId: {0}", processCameraThreadId);
            ImGuiIV.Text("processVehicleThreadId: {0}", processVehicleThreadId);

            ImGuiIV.End();

            // Drawing test
            ctx.AddLine(new Vector2(0f, 0f), new Vector2(800f, 800f), Color.Red, 1f);
            ctx.AddRectFilled(new Vector2(20f, 20f), new Vector2(40f, 40f), Color.Blue, 0f, eImDrawFlags.None);
            ctx.AddImageRotated(discordImagePtr, new RectangleF(new PointF(10f, 10f), new SizeF(width, height)), 0f, Color.White);
            ctx.AddText(new Vector2(300f, 200f), Color.Red, "Hello world!");
        }
        private void Main_OnFirstD3D9Frame(IntPtr devicePtr)
        {
            // Try create image
            if (ImGuiIV.CreateTextureFromMemory(Properties.Resources.discordTestLogo, out IntPtr ptr, out int imageWidth, out int imageHeight, out eResult result))
            {
                discordImagePtr = ptr;
                width = imageWidth;
                height = imageHeight;
            }
        }

        private void RAGE_OnWndProcMessageReceived(IntPtr hWnd, uint msg, UIntPtr wParam, IntPtr lParam)
        {
            // Received a windows message
        }

        bool lightActive;

        int playerChar;

        // flashlight test
        public float Intensity = 15.1f;
        public float Range = 40.0f;

        public float innerConeAngle = 1f;
        public float volConeAngle = 15.0f;
        public float volScale = 15.0f;

        public float volIntensity = 40f;
        public float flashlightTargetVolIntensity = 10f;

        public bool enablePlayerFlashlight = true;
        public bool debugCorona;

        public Vector3 AnnhiOffset = new Vector3();
        public Vector3 target = new Vector3(10f, -0.6f, 0f);

        private int flashlightTxd;

        private uint GetModelHashFromIndex(int modelIndex)
        {
            if (modelIndex >= 0 && modelIndex < 30999)
                return IVModelInfo.ModelInfos[modelIndex].Hash;

            return 0;
        }

        int missionTrain1;
        int eddieLowChar;
        NativeTaskSequence eddieTaskSequence;
        NativeTaskSequence playerTaskSequence;
        bool skipDamageBoneCheck;
        NativeCamera eddieCamera;

        int level1_limo;

        public float pickupRange = 100f;

        private List<int> missionTrains = new List<int>();

        //    // Invoke the native with the given context
        //    IVNativeInvoke.Invoke((uint)eNativeHash.NATIVE_GET_INTERIOR_FROM_CHAR, context);

        //    // TODO: READ RESULT FROM NATIVE HERE
        //    context.GetResult();

        IVPed dummyPed;

        // Runs every frame when in-game
        private void Main_WaitTick(object sender, EventArgs e)
        {
            // Prints "Tick from WaitTick event!" every 3000 milliseconds (3 seconds) as set in the constructor of this script
            // IVGame.Console.Print("Tick from WaitTick event!");
        }

        // This is the same rockstar uses for the RAGE.AtStringHash function
        int mirrorPedHandle;

        private void Main_Tick(object sender, EventArgs e)
        {
            tickThreadId = Thread.CurrentThread.ManagedThreadId;

            while (MainThreadQueue.TryDequeue(out Action action))
                action?.Invoke();

            TheDelayedCaller.Process();

            UpdatePlayerState();
            TickAnimationMirror();
            TickDeathScreen();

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
            GET_CHAR_COORDINATES(playerChar, out playerPos);
        }

        /// <summary>Mirrors the player's current animations onto a test ped; K (re)spawns that ped.</summary>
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

            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_K, false))
            {
                // Replace the previous mirror ped instead of leaking one per key press.
                if (mirrorPedHandle != 0 && DOES_CHAR_EXIST(mirrorPedHandle))
                    DELETE_CHAR(ref mirrorPedHandle);

                CREATE_CHAR((int)ePedType.PED_TYPE_CIV_MALE, (int)RAGE.AtStringHash("SUPERLOD"), playerPos + new Vector3(2f, 0f, 0f), out mirrorPedHandle, true);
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

        private void Main_ProcessPad(UIntPtr padPtr)
        {
        }
        private void Main_ProcessAutomobile(UIntPtr vehPtr)
        {
            processVehicleThreadId = Thread.CurrentThread.ManagedThreadId;

            if (!ExperimentPassengerSeatMarkers)
                return;

            IVVehicle veh = IVVehicle.FromUIntPtr(vehPtr);

            if (veh != null)
            {
                //veh.Alpha = 180; // Sets the alpha property of each vehicle in the world to 180.

                UIntPtr[] pass = veh.Passengers;

                if (pass == null)
                    return;

                if (pass[0] != UIntPtr.Zero) // Front Left
                {
                    IVPed passFL = IVPed.FromUIntPtr(pass[0]);
                    Vector3 pos = passFL.Matrix.Pos;
                    DRAW_CHECKPOINT(pos, 1f, Color.Red);
                }
                if (pass[1] != UIntPtr.Zero) // Back Right
                {
                    IVPed passBR = IVPed.FromUIntPtr(pass[1]);
                    Vector3 pos = passBR.Matrix.Pos;
                    DRAW_CHECKPOINT(pos, 1f, Color.Green);
                }
                if (pass[2] != UIntPtr.Zero) // Back Left
                {
                    IVPed passBL = IVPed.FromUIntPtr(pass[2]);
                    Vector3 pos = passBL.Matrix.Pos;
                    DRAW_CHECKPOINT(pos, 1f, Color.Blue);
                }
            }
        }
        private void Main_ProcessCamera(object sender, EventArgs e)
        {
            IVCam c = IVCamera.TheFinalCam;

            processCameraThreadId = Thread.CurrentThread.ManagedThreadId;

            if (c != null)
            {
                // Add an offset to the camera
                // CamOffsetRight, CamOffsetUp, CamOffsetAt, CamOffsetPos
                //c.Matrix = IVMatrix.Add(c.Matrix, IVMatrix.Zero.SetPosition(CamOffsetPos));
            }
        }

        // When this script receives a script command
        private object Main_ScriptCommandReceived(Script fromScript, object[] args, string command)
        {
            IVGame.Console.PrintWarning(string.Format("Received a script command from script {0}. Command: {1}", fromScript.GetName(), command));
            return "I received the command!";
        }

        private void Main_KeyDown(object sender, KeyEventArgs e)
        {
            // Creates an explosion infront of the player
            if (e.KeyCode == Keys.NumPad9)
            {
                // Get player coordinates
                GET_CHAR_COORDINATES(playerChar, out Vector3 pos);

                // Get player heading
                GET_CHAR_HEADING(playerChar, out float heading);

                // Get position infront of player
                Vector3 v = Helper.GetPositionInFrontOfEntity(pos, Helper.HeadingToDirection(heading), 12f);

                // Create explosion
                ADD_EXPLOSION(v.X, v.Y, v.Z, (int)eExplosion.EXPLOSION_ROCKET, 10f, true, false, 0.5f);
            }

            if (e.KeyCode == Keys.B)
            {
                // Load model
                uint modelHash = RAGE.AtStringHash("nj04ladder04");
                IVStreaming.ScriptRequestModel((int)modelHash);
                IVStreaming.LoadAllRequestedModels(false);

                // Spawn ladder at pos
                CREATE_OBJECT((int)modelHash, new Vector3(-543.246f, 1430.262f, 13.5f), out ladderObject, false);
                SET_OBJECT_HEADING(ladderObject, 0.08588995f);
                SET_OBJECT_ROTATION(ladderObject, -10f, 0f, 0f);

                //IVObject o = IVObject.FromUIntPtr(IVPools.GetObjectPool().GetAt((uint)obj));
                //o.
            }
            if (e.KeyCode == Keys.N)
            {
                if (ladderObject != 0)
                    DELETE_OBJECT(ref ladderObject);
            }

            if (e.KeyCode == Keys.U)
            {
                // IV-SDK Task test
                int playerHandle = (int)IVPools.GetPedPool().GetIndex(IVPlayerInfo.FindThePlayerPed());

                // The KeyUp and KeyDown events will now get raised from the ProcessPad event which does NOT use the CTheScripts.SetDummyThread(); and CTheScripts.RestorePreviousThread(); method!
                // SO SIMPLY DOING THIS NO LONGER WORKS IN IV-SDK.NET v0.8 AND UP:
                //_TASK_FALL_AND_GET_UP(playerHandle, 1, 1);

                // To get native tasks to work in the KeyUp and KeyDown events you will have to do this:
                IVTheScripts.SetDummyThread();
                _TASK_FALL_AND_GET_UP(playerHandle, 1, 1);
                IVTheScripts.RestorePreviousThread();

                ShowSubtitleMessage("IV-SDK Task test");

                // Mouse test
                //CGame.Mouse.IsVisible = !CGame.Mouse.IsVisible;
            }

            if (e.KeyCode == Keys.NumPad4)
            {
                // Opens the ImGui test window
                // ImGuiTestOpen = true;
            }
            if (e.KeyCode == Keys.NumPad6)
            {
                if (ladderObject != 0)
                {
                    IVTask task = IVTaskComplexClimbLadder.Create(IVObject.FromUIntPtr(IVPools.GetObjectPool().GetAt((uint)ladderObject)), 0, 1);
                    IVTheScripts.GivePedScriptedTask((int)IVPools.GetPedPool().GetIndex(IVPlayerInfo.FindThePlayerPed()), task, 0);
                }
            }

            if (e.KeyCode == Keys.J)
            {
            }
            if (e.KeyCode == Keys.K)
            {
            }
        }
    }
}
