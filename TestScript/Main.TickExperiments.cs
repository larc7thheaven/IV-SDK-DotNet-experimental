using System;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Threading;
using System.Windows.Forms;

using CCL.GTAIV;

using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using IVSDKDotNet.Enums;
using static IVSDKDotNet.Native.Natives;

namespace TestScript
{
    // Experiments that do not run by default.
    // Each one is off by default and can be switched on from the script's inspector
    // (the Experiment* fields below) instead of editing the code.
    public partial class Main
    {
        [Separator("Tick experiments (off by default)")]
        // Keys of the experiments. Only the network experiments share some of theirs (J to N): use one of those at a time.
        private const eImGuiKey KeySpawnMirrorPed = eImGuiKey.ImGuiKey_P;
        private const eImGuiKey KeyAnnounceBusStop = eImGuiKey.ImGuiKey_I;
        private const eImGuiKey KeyLogPedPool = eImGuiKey.ImGuiKey_Y;
        private const eImGuiKey KeyDelayedCallerDemo = eImGuiKey.ImGuiKey_T;

        public bool ExperimentAnimationMirror;
        public bool ExperimentDeathScreen;
        public bool ExperimentHudDebugSubtitles;
        public bool ExperimentPedPoolLogging;
        public bool ExperimentNetworkSessionTakeover;
        public bool ExperimentNetworkKillerNotice;
        public bool ExperimentMissionOutcomeTracking;
        public bool ExperimentWeaponLaserPointer;
        public bool ExperimentClientBroadcast;
        public bool ExperimentBlackoutRadio;
        public bool ExperimentHostBroadcast;
        public bool ExperimentFlashlights;
        public bool ExperimentBusStopAnnouncement;
        public bool ExperimentEddieLowAmbush;
        public bool ExperimentSecurityCameraLights;
        public bool ExperimentDelayedCallerDemo;
        public bool ExperimentApiSmokeTests;
        public bool ExperimentPassengerSeatMarkers;

        // Broadcast experiment state
        private bool hostBroadcastRegistered;
        private HostSyncedSettings syncedSettings;
        private GCHandle syncedSettingsHandle;
        private ClientSyncedSettings clientSettings;
        private GCHandle clientSettingsHandle;
        private bool wasSpawned;

        private ClientBroadcastBlock clientTransmission;
        private GCHandle clientTransmissionHandle;
        private bool clientBroadcastRegistered;

        // Lights of security cameras
        public Vector3 CameraLightOffset = new Vector3(0.200f, -0.570f, 0.115f);

        public Vector3 CCTVCameraLightOffset = new Vector3(0.500f, 0.300f, 2.700f);
        public Vector3 CCTVCameraLightOffset2 = new Vector3(0.100f, 1.300f, 2.700f);
        public Vector3 CCTVCameraLightOffset3 = new Vector3(-0.600f, 0.800f, 2.700f);
        private bool lightActive;

        // Flashlights
        public float Intensity = 15.1f;
        public float Range = 40.0f;

        public float InnerConeAngle = 1f;
        public float VolConeAngle = 15.0f;
        public float VolScale = 15.0f;

        public float VolIntensity = 40f;
        public float FlashlightTargetVolIntensity = 10f;

        public bool EnablePlayerFlashlight = true;
        public bool DebugCorona;

        public Vector3 FlashlightTarget = new Vector3(10f, -0.6f, 0f);

        private int flashlightTxd;

        // Eddie Low
        private int missionTrain1;
        private int eddieLowChar;
        private NativeTaskSequence eddieTaskSequence;
        private NativeTaskSequence playerTaskSequence;
        private bool skipDamageBoneCheck;
        private NativeCamera eddieCamera;

        // Bus stop
        private int limousine;

        private void SetSyncedAddress(string address)
        {
            syncedSettings.Address = new char[HostSyncedSettings.AddressLength];

            // The marshaled array is fixed-size; longer input would throw IndexOutOfRangeException.
            int length = Math.Min(address.Length, HostSyncedSettings.AddressLength);
            for (int i = 0; i < length; i++)
                syncedSettings.Address[i] = address[i];
        }

        /// <summary>Shows the audible music track name and the player's max armour as subtitles.</summary>
        private void TickHudDebugSubtitles()
        {
            GET_PLAYER_MAX_ARMOUR((int)GET_PLAYER_ID(), out uint maxArmour);
            string subtitle = "Max armour: " + maxArmour;

            uint trackId = GET_AUDIBLE_MUSIC_TRACK_TEXT_ID();
            if (trackId > 1)
            {
                string label = string.Format("TM_82_{0}", trackId);

                if (DOES_TEXT_LABEL_EXIST(label))
                    subtitle += "~n~" + GET_STRING_FROM_TEXT_FILE(label);
            }

            ShowSubtitleMessage(subtitle);
        }

        /// <summary><see cref="KeyLogPedPool"/> prints the handle of every ped in the pool to the console.</summary>
        private void TickPedPoolLogging()
        {
            if (!ImGuiIV.IsKeyPressed(KeyLogPedPool, false))
                return;

            // log peds
            IVGame.Console.Print("- - - - PEDS - - - -");
            IVPool ivpedpool = IVPools.GetPedPool();
            for (int i = 0; i < ivpedpool.Count; i++)
            {
                UIntPtr ptr = ivpedpool.Get(i);

                if (ptr == UIntPtr.Zero)
                    continue;

                if (ptr == IVPlayerInfo.FindThePlayerPed())
                    IVGame.Console.PrintEx("Handle: {0} (PLAYER)", ivpedpool.GetHandle(ptr));
                else
                    IVGame.Console.PrintEx("Handle: {0}", ivpedpool.GetHandle(ptr));
            }
        }

        /// <summary>In the fake network session, stops the stock MP scripts; M spawns/aims a dummy ped.</summary>
        private void TickNetworkSessionTakeover()
        {
            if (!IsNetworkSession)
                return;

            for (int i = 0; i < NativeGame.IV_GameScripts.Length; i++)
            {
                string name = NativeGame.IV_GameScripts[i];

                if (GET_NUMBER_OF_INSTANCES_OF_STREAMED_SCRIPT(name) != 0)
                    TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME(name);
            }

            SET_THIS_MACHINE_RUNNING_SERVER_SCRIPT(false);

            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_M, false))
            {
                if (dummyPed == null)
                {
                    dummyPed = NativeWorld.SpawnPed("M_Y_GTRI_LO_02", PlayerPos + new Vector3(3f, 0f, 0f), out int h, false);
                    GIVE_WEAPON_TO_CHAR(h, (int)eWeaponType.WEAPON_PISTOL, 9999, true);
                }
                else
                {
                    _TASK_AIM_GUN_AT_COORD(dummyPed.GetHandle(), PlayerPos.X, PlayerPos.Y, PlayerPos.Z + 20f, 1000);
                }
            }
        }

        /// <summary>Shows who killed the player in a network game.</summary>
        private void TickNetworkKillerNotice()
        {
            if (!IVNetwork.IsNetworkGameRunning())
                return;

            int networkKillerOfPlayer = FIND_NETWORK_KILLER_OF_PLAYER((int)GET_PLAYER_ID());

            if (networkKillerOfPlayer != (int)GET_PLAYER_ID())
            {
                if (IS_PLAYER_DEAD((int)GET_PLAYER_ID()))
                    ShowSubtitleMessageEx("{0} killed you!", GET_PLAYER_NAME(networkKillerOfPlayer));
            }
        }

        /// <summary>Tracks whether the last mission was passed or failed via the mission stats.</summary>
        private void TickMissionOutcomeTracking()
        {
            if (GET_MISSION_FLAG())
            {
                wasOnMission = true;
                completedMission = false;
                failedMission = false;
                storedFailedMissions = GET_INT_STAT((int)eIntStatistic.STAT_MISSIONS_FAILED);
            }
            else if (wasOnMission)
            {
                wasOnMission = false;
                completedMission = true;
                failedMission = storedFailedMissions != GET_INT_STAT((int)eIntStatistic.STAT_MISSIONS_FAILED);
            }
        }

        /// <summary>Draws a red laser cone from the player's weapon and shows the current vehicle pointer.</summary>
        private void TickWeaponLaserPointer()
        {
            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
            if (playerPed.Vehicle != UIntPtr.Zero)
            {
                IVVehicle v = IVVehicle.FromUIntPtr(playerPed.Vehicle);

                ShowSubtitleMessageEx("{0} - {1}", v.GetUIntPtr().ToUInt32().ToString("X"), (v.GetUIntPtr().ToUInt32() + 8).ToString("X"));
            }

            if (playerPed.WeaponData.WeaponObject != null)
            {
                GetWeaponLightLine(playerPed.WeaponData.WeaponObject.GetHandle(), true, out Vector3 start, out Vector3 end);
                DrawLightLineCoronas(start, end);
                GET_INTERIOR_FROM_CHAR(playerChar, out int interior);

                LightHelper.DrawLightCone(start, Vector3.Normalize(end - start), Color.Red, Intensity, Range, InnerConeAngle, VolConeAngle, VolIntensity, VolScale, 0, 0, interior, playerPed.GetUIntPtr().ToUInt32());
            }
        }

        /// <returns>False if the struct is registered already.</returns>
        private bool TryRegisterClientBroadcast()
        {
            if (clientTransmissionHandle.IsAllocated)
                return false;

            clientTransmission = new ClientBroadcastBlock()
            {
                Size = 32,
                Values = new ClientBroadcastValue[32]
            };

            clientTransmissionHandle = AllocatePinned(clientTransmission, out int size);
            IVGame.Console.PrintErrorEx("clientTransmission Size: {0}", size);
            REGISTER_CLIENT_BROADCAST_VARIABLES(clientTransmissionHandle.AddrOfPinnedObject(), size / 4, 5);
            return true;
        }

        /// <summary>Registers a client broadcast struct (K), frees it (L), writes to it (N) and shows its values.</summary>
        private void TickClientBroadcastExperiment()
        {
            bool isNetworkGameRunning = IVNetwork.IsNetworkGameRunning();

            if (isNetworkGameRunning && !clientBroadcastRegistered)
            {
                TryRegisterClientBroadcast();
                clientBroadcastRegistered = true;
            }

            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_K, false))
            {
                if (!isNetworkGameRunning)
                    ShowSubtitleMessage("cannot register client struct: network game not running");
                else if (TryRegisterClientBroadcast())
                    ShowSubtitleMessage("registered client struct");
                else
                    ShowSubtitleMessage("client struct is already registered");
            }
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_L, false))
            {
                // Free allocated network memory
                if (clientTransmissionHandle.IsAllocated)
                {
                    clientTransmissionHandle.Free();
                    ShowSubtitleMessage("freed allocated client struct");
                }
                else
                {
                    ShowSubtitleMessage("client struct already freed");
                }
            }
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_N, false))
            {
                if (clientTransmissionHandle.IsAllocated)
                {
                    clientTransmission.Values[GET_PLAYER_ID()].Value = 69;

                    // Update the internally registered structure
                    Marshal.StructureToPtr(clientTransmission, clientTransmissionHandle.AddrOfPinnedObject(), true);

                    IVGame.ShowSubtitleMessageEx("set value 69 at index {0} in client struct", GET_PLAYER_ID());
                }
                else
                {
                    ShowSubtitleMessage("cannot set value: client struct is not allocated");
                }
            }

            if (clientTransmissionHandle.IsAllocated)
            {
                // Read the values of the struct in memory and update our managed struct
                clientTransmission = Marshal.PtrToStructure<ClientBroadcastBlock>(clientTransmissionHandle.AddrOfPinnedObject());

                string str = "";
                for (int i = 0; i < 32; i++)
                {
                    int value = clientTransmission.Values[i].Value;

                    str += value.ToString() + ", ";
                }
                ShowSubtitleMessage(str);
            }
        }

        /// <summary>Registers host and client broadcast variables. K and J change the host ones, L and M the client ones.</summary>
        private void TickHostBroadcastExperiment()
        {
            if (!IVNetwork.IsNetworkGameRunning())
            {
                FreeBroadcastVariables();
                return;
            }

            if (!hostBroadcastRegistered)
            {
                RegisterBroadcastVariables();
                hostBroadcastRegistered = true;
            }

            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_K, false))
            {
                syncedSettings.SpawnLightning = true;
                syncedSettings.SpawnPosX = 2.65f;
                syncedSettings.SpawnPosY = 9.99f;
                syncedSettings.SpawnPosZ = 57.57f;
                syncedSettings.Pos = Vector3.One;
                SetSyncedAddress("192.168.2.138:8000");

                Marshal.StructureToPtr(syncedSettings, syncedSettingsHandle.AddrOfPinnedObject(), false);
            }
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_J, false))
            {
                syncedSettings.SpawnLightning = false;

                Marshal.StructureToPtr(syncedSettings, syncedSettingsHandle.AddrOfPinnedObject(), false);
            }

            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_L, false))
                SendClientValues(69);
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_M, false))
                SendClientValues(0);

            // What the host sent
            bool shouldSpawn = Marshal.PtrToStructure<HostSyncedSettings>(syncedSettingsHandle.AddrOfPinnedObject()).SpawnLightning;
            if (shouldSpawn && !wasSpawned)
                ShowSubtitleMessage("SPAWN NOW!");

            wasSpawned = shouldSpawn;
        }
        private void RegisterBroadcastVariables()
        {
            syncedSettings = new HostSyncedSettings();
            syncedSettingsHandle = AllocatePinned(syncedSettings, out int hostSize);
            REGISTER_HOST_BROADCAST_VARIABLES(syncedSettingsHandle.AddrOfPinnedObject(), hostSize / 4, 5);

            clientSettings = new ClientSyncedSettings
            {
                Values = new ClientSyncedValue[ClientSyncedSettings.MaxPlayers]
            };
            clientSettingsHandle = AllocatePinned(clientSettings, out int clientSize);
            REGISTER_CLIENT_BROADCAST_VARIABLES(clientSettingsHandle.AddrOfPinnedObject(), clientSize / 4, 5);
        }
        private void FreeBroadcastVariables()
        {
            if (syncedSettingsHandle.IsAllocated)
                syncedSettingsHandle.Free();
            if (clientSettingsHandle.IsAllocated)
                clientSettingsHandle.Free();

            hostBroadcastRegistered = false;
        }
        private void SendClientValues(int value)
        {
            for (int i = 0; i < clientSettings.Values.Length; i++)
                clientSettings.Values[i].Value = value;

            Marshal.StructureToPtr(clientSettings, clientSettingsHandle.AddrOfPinnedObject(), false);

            SEND_CLIENT_BROADCAST_VARIABLES_NOW();
        }
        /// <summary>Copies the variables into memory that never moves, because the game keeps its address.</summary>
        private static GCHandle AllocatePinned<T>(T value, out int size)
        {
            size = Marshal.SizeOf(value);
            GCHandle handle = GCHandle.Alloc(new byte[size], GCHandleType.Pinned);
            Marshal.StructureToPtr(value, handle.AddrOfPinnedObject(), false);
            return handle;
        }

        /// <summary>Draws weapon flashlights for cops and the player, fading the volumetric light with fog.</summary>
        private void TickFlashlights()
        {
            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());

            // Load flashlight txd
            if (flashlightTxd == 0)
                flashlightTxd = LOAD_TXD("flashlight");

            int slot = IVTxdStore.FindTxdSlot("flashlight");

            eWeather oldWeatherType = (eWeather)IVWeather.OldWeatherType;
            eWeather newWeatherType = (eWeather)IVWeather.NewWeatherType;

            // Follows the fog while it comes or goes
            float oldIntensity = oldWeatherType == eWeather.WEATHER_FOGGY ? FlashlightTargetVolIntensity : 0f;
            float newIntensity = newWeatherType == eWeather.WEATHER_FOGGY ? FlashlightTargetVolIntensity : 0f;
            float volumetricLightIntensity = Lerp(oldIntensity, newIntensity, IVWeather.InterpolationValue);

            // flashlight for cops
            IVPool pedPool = IVPools.GetPedPool();
            for (int i = 0; i < pedPool.Count; i++)
            {
                UIntPtr ptr = pedPool.Get(i);

                if (ptr == UIntPtr.Zero)
                    continue;
                if (ptr == playerPed.GetUIntPtr())
                    continue;

                IVPed ped = IVPed.FromUIntPtr(ptr);

                if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_O, false))
                {
                    IVGame.Console.PrintWarning("Trying to remove ped " + ptr.ToString() + ". RemovePed func returned: " + IVPedFactoryNY.ThePedFactory.DeletePed(ped));
                    continue;
                }

                if (ped.GetPedType() != ePedType.PED_TYPE_COP)
                    continue;

                if (ped.WeaponData.WeaponObject == null)
                    continue;

                int weaponObjHandle = ped.WeaponData.WeaponObject.GetHandle();
                if (weaponObjHandle == 0 || !DOES_OBJECT_EXIST(weaponObjHandle))
                    continue;

                GetWeaponLightLine(weaponObjHandle, false, out Vector3 start, out Vector3 end);
                GET_INTERIOR_AT_COORDS(start, out int interior);

                DrawFlashlight(start, end, Range, volumetricLightIntensity, GetFreeDistanceFraction(start, end), slot, interior, ptr);
            }

            if (playerPed.WeaponData.WeaponObject != null && EnablePlayerFlashlight)
            {
                GetWeaponLightLine(playerPed.WeaponData.WeaponObject.GetHandle(), true, out Vector3 start, out Vector3 end);
                DrawLightLineCoronas(start, end);
                GET_INTERIOR_FROM_CHAR(playerChar, out int interior);

                float volumetricScale = GetFreeDistanceFraction(start, end);
                DrawFlashlight(start, end, Range * volumetricScale, volumetricLightIntensity, volumetricScale, slot, interior, playerPed.GetUIntPtr());
            }
        }

        /// <summary>Gets where the light of a weapon starts and the point it shines at.</summary>
        /// <param name="fromTopOfBarrel">True to start at the top of the barrel, false to start at its middle.</param>
        private void GetWeaponLightLine(int weaponObject, bool fromTopOfBarrel, out Vector3 start, out Vector3 end)
        {
            GET_OBJECT_MODEL(weaponObject, out uint model);
            GET_MODEL_DIMENSIONS(model, out Vector3 _, out Vector3 max);

            Vector3 startOffset = fromTopOfBarrel ? new Vector3(max.X - 0.085f, 0f, max.Z / 2f) : new Vector3(max.X, 0f, 0f);
            GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObject, startOffset, out start);
            GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObject, FlashlightTarget, out end);
        }
        private void DrawLightLineCoronas(Vector3 start, Vector3 end)
        {
            if (!DebugCorona)
                return;

            DRAW_CORONA(start, 20f, 0, 0f, Color.Red);
            DRAW_CORONA(end, 20f, 0, 0f, Color.Blue);
        }
        /// <summary>Gets how much of the way to <paramref name="end"/> is free: 1 if nothing is in between.</summary>
        private float GetFreeDistanceFraction(Vector3 start, Vector3 end)
        {
            if (IVWorld.ProcessLineOfSight(start, end, out IVLineOfSightResults hit, 2))
                return Vector3.Distance(start, hit.EndPosition) / FlashlightTarget.X;

            return 1f;
        }
        private void DrawFlashlight(Vector3 start, Vector3 end, float range, float volumetricIntensity, float volumetricScale, int txdSlot, int interior, UIntPtr owner)
        {
            LightHelper.DrawLightCone(start, Vector3.Normalize(end - start), Color.White, Intensity, range, InnerConeAngle, VolConeAngle, volumetricIntensity, volumetricScale, txdSlot, (int)RAGE.AtStringHash("torch2"), interior, owner.ToUInt32());
        }

        /// <summary>K plays a GPS bong and speaks a bus stop announcement with the street name.</summary>
        private void TickBusStopAnnouncement()
        {
            if (!ImGuiIV.IsKeyPressed(KeyAnnounceBusStop, false))
                return;

            if (limousine != 0)
            {
                MARK_OBJECT_AS_NO_LONGER_NEEDED(limousine);
                DELETE_OBJECT(ref limousine);
            }

            PLAY_SOUND_FRONTEND(-1, "GENERAL_GPS_BONG");

            StartNewTask(() =>
            {
                using (SpeechSynthesizer synthesizer = new SpeechSynthesizer())
                {
                    synthesizer.SetOutputToDefaultAudioDevice();
                    //synthesizer.SelectVoice("Microsoft David Desktop"); // Needs "English (United States)" language installed on the system
                    synthesizer.SelectVoice("Microsoft Zira Desktop"); // Needs "English (United States)" language installed on the system

                    InstalledVoice[] voices = synthesizer.GetInstalledVoices().ToArray();
                    for (int i = 0; i < voices.Length; i++)
                    {
                        InstalledVoice voice = voices[i];
                        IVGame.Console.Print(string.Format("Name: {0}, Gender: {1}, Age: {2}", voice.VoiceInfo.Name, voice.VoiceInfo.Gender, voice.VoiceInfo.Age));
                    }

                    synthesizer.Volume = 80;

                    string streetName = NativeWorld.GetStreetName(PlayerPos).Replace("St", "Street").Replace("Ave", "Avenue").Replace("RD", "Road");
                    synthesizer.Speak("We're approaching the last stop, please make sure you have all your belongings.");
                    synthesizer.Speak(string.Format("The next stop is, {0}.", streetName));
                }

                return null;
            });
        }

        /// <summary>Scripted sequence near the subway: Eddie Low knocks the player onto the tracks.</summary>
        private void TickEddieLowAmbush()
        {
            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());

            if (IS_CHAR_IN_AREA_3D(playerChar, -507.9793f, 324.5941f, 6f, -503.9132f, 318.3172f, 10f, false))
                PrepareEddieLowAmbush(playerPed);
            else if (eddieLowChar == 0 && IS_CHAR_IN_AREA_3D(playerChar, -502.9015f, 320.2921f, 6f, -501.8107f, 317.7676f, 10f, false))
                StartEddieLowAmbush(playerPed);

            if (eddieLowChar == 0 || eddieTaskSequence == null)
                return;

            if (eddieTaskSequence.GetProgress() == 1)
                LookBackAtEddieLow(playerPed);

            if (!skipDamageBoneCheck && GET_CHAR_LAST_DAMAGE_BONE(playerChar, out int _))
            {
                KnockPlayerOut(playerPed);
                CLEAR_CHAR_LAST_DAMAGE_BONE(playerChar);
                skipDamageBoneCheck = true;
            }
        }
        private void PrepareEddieLowAmbush(IVPed playerPed)
        {
            // Tell player to walk to position automatically for scripted sequence
            if (playerTaskSequence == null)
            {
                playerTaskSequence = new NativeTaskSequence();
                playerTaskSequence.AddTask.GoTo(new Vector3(-504.1197f, 319.4015f, 6.97764f), true);
                playerTaskSequence.AddTask.GoTo(new Vector3(-496.4236f, 319.3172f, 7.066974f), true);
                playerTaskSequence.Perform(playerPed);
            }

            // Create camera
            if (eddieCamera == null)
            {
                eddieCamera = NativeCamera.Create();
                eddieCamera.Position = new Vector3(-506.511f, 326.005f, 7.235f);
                eddieCamera.Rotation = new Vector3(-1.611f, 0f, -154.030f);
                eddieCamera.FOV = 45f;
            }

            if (!HAVE_ANIMS_LOADED("amb@shock_events"))
                REQUEST_ANIMS("amb@shock_events");
            if (!HAVE_ANIMS_LOADED("reaction@male_flee"))
                REQUEST_ANIMS("reaction@male_flee");
        }
        private void StartEddieLowAmbush(IVPed playerPed)
        {
            CLEAR_CHAR_LAST_DAMAGE_BONE(playerChar);
            skipDamageBoneCheck = false;

            // Get offset positions of player
            GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(playerChar, new Vector3(0f, -1.1f, 0f), out Vector3 playerBehindPos);

            // Load models
            int trainModel = (int)RAGE.AtStringHash("SUBWAY_HI");
            int eddieModel = (int)RAGE.AtStringHash("IG_EDDIELOW");
            IVStreaming.ScriptRequestModel(trainModel);
            IVStreaming.ScriptRequestModel(eddieModel);
            IVStreaming.LoadAllRequestedModels(false);

            // Create eddie low char
            Vector3 eddieSpawnPos = new Vector3(-505.9756f, 324.373f, 6.760248f);
            CREATE_CHAR((int)ePedType.PED_TYPE_CIV_MALE, eddieModel, eddieSpawnPos, out eddieLowChar, false);

            if (eddieLowChar == 0)
                return;

            // Eddie was spawned, make a audable fence noise which makes the player suspicious
            playerPed.GetTaskController().ClearAll();
            PLAY_SOUND_FROM_POSITION(-1, "COLLISIONS_COLLISIONS_WIREFENCE_1_F", eddieSpawnPos);
            playerPed.GetAnimationController().Play("amb@shock_events", "look_over_shoulder", 4f, AnimationFlags.PlayInUpperBodyWithWalk);

            eddieCamera.Activate();

            GIVE_WEAPON_TO_CHAR(eddieLowChar, (int)eWeaponType.WEAPON_BASEBALLBAT, 1, true);

            UNLOCK_RAGDOLL(eddieLowChar, false);
            SET_CHAR_AS_MISSION_CHAR(eddieLowChar);
            SET_CHAR_HEADING(eddieLowChar, 200f);

            // Tell eddie to go behind the player
            eddieTaskSequence = new NativeTaskSequence();
            eddieTaskSequence.AddTask.RunTo(playerBehindPos, true);
            eddieTaskSequence.AddTask.TurnTo(playerPed);
            eddieTaskSequence.AddTask.FightAgainst(playerPed, 2100);
            eddieTaskSequence.Perform(eddieLowChar);

            TheDelayedCaller.Add(TimeSpan.FromSeconds(25d), "Main", EndEddieLowAmbush);
        }
        private void EndEddieLowAmbush()
        {
            // Delete train
            if (missionTrain1 != 0)
            {
                MARK_MISSION_TRAIN_AS_NO_LONGER_NEEDED(missionTrain1);
                DELETE_MISSION_TRAIN(ref missionTrain1);
            }

            // Delete eddie
            if (eddieLowChar != 0)
            {
                MARK_CHAR_AS_NO_LONGER_NEEDED(eddieLowChar);
                DELETE_CHAR(ref eddieLowChar);
            }

            SWITCH_RANDOM_TRAINS(true);
        }
        private void LookBackAtEddieLow(IVPed playerPed)
        {
            SAY_AMBIENT_SPEECH(eddieLowChar, "WAIT_FOR_ME", false, true, 0);

            eddieCamera.Position = new Vector3(-497.451f, 323.285f, 8.083f);
            eddieCamera.Rotation = new Vector3(-8.540f, 0f, 125.387f);

            // Play look back anim
            PedAnimationController playerAnimController = playerPed.GetAnimationController();

            if (!playerAnimController.IsPlaying("reaction@male_flee", "back"))
                playerAnimController.Play("reaction@male_flee", "back", 2.5f);
        }
        private void KnockPlayerOut(IVPed playerPed)
        {
            SWITCH_PED_TO_RAGDOLL(playerChar, 10000, -1, false, true, true, false);
            playerPed.ApplyForce(new Vector3(0, 0f, -1f));

            DO_SCREEN_FADE_OUT(600);

            if (!HAVE_ANIMS_LOADED("injured"))
                REQUEST_ANIMS("injured");

            TheDelayedCaller.Add(TimeSpan.FromSeconds(3d), "Main", () =>
            {
                PutPlayerOnLedge(playerPed);
                PushPlayerOntoTracks(playerPed);
            });
        }
        private void PutPlayerOnLedge(IVPed playerPed)
        {
            eddieCamera.Deactivate();

            SWITCH_PED_TO_ANIMATED(playerChar, true);

            REMOVE_WEAPON_FROM_CHAR(eddieLowChar, (int)eWeaponType.WEAPON_BASEBALLBAT);

            // Create train
            CREATE_MISSION_TRAIN(0, -482.9662f, 499.6726f, -8.851006f, 0, out missionTrain1); // Left train track
            SWITCH_RANDOM_TRAINS(false);

            // Teleport player onto ledge and face in the right direction
            playerPed.Teleport(new Vector3(-482.8688f, 320.8487f, 11.09488f), false, true);
            playerPed.SetHeading(280f);

            // This is just to get the player to lay on the ledge as if he was being carried on there
            playerPed.GetAnimationController().Play("injured", "inj_back_idle", 1f);

            // Teleport eddie next to the ledge for the push down
            SET_CHAR_COORDINATES(eddieLowChar, new Vector3(-482.7609f, 320.2921f, 10.13823f));
            SET_CHAR_HEADING(eddieLowChar, 0f);
        }
        private void PushPlayerOntoTracks(IVPed playerPed)
        {
            // After 1 second we activate ragdoll so player is actually laying on the ledge and is not playing an animation.
            // This has the advantage of being able to use the awesome physics of GTA IV, to make it look like the player is being pushed down.
            TheDelayedCaller.Add(TimeSpan.FromSeconds(1d), "Main", () =>
            {
                playerPed.ActivateDrunkRagdoll(5000);
                NativeCamera.GetGameCam().SetDrunkEffect(0.8f, 10000);
                DO_SCREEN_FADE_IN(1700);
            });

            // After 2 seconds we push the player down and tell the train to start driving
            TheDelayedCaller.Add(TimeSpan.FromSeconds(2.3d), "Main", () =>
            {
                SAY_AMBIENT_SPEECH(eddieLowChar, "TARGET", true, true, 0);

                PedTaskController.FromHandle(eddieLowChar).PlayAnimation("ped", "open_door_shove", 2.5f, AnimationFlags.PlayInUpperBodyOnly);

                playerPed.ApplyForce(new Vector3(0f, 2.35f, 0f));

                SET_TRAIN_CRUISE_SPEED(missionTrain1, 20f);
                SET_TRAIN_SPEED(missionTrain1, 20f);
            });

            // Player should say something
            TheDelayedCaller.Add(TimeSpan.FromSeconds(6d), "Main", () =>
            {
                SET_PLAYER_MOOD_PISSED_OFF((int)GET_PLAYER_ID(), 150);
                playerPed.SayAmbientSpeech("MISSION_FAIL_RAGE");
            });

            // Now eddie should say something and run away
            TheDelayedCaller.Add(TimeSpan.FromSeconds(7.1d), "Main", () =>
            {
                SAY_AMBIENT_SPEECH(eddieLowChar, "SHOOT_AT_ENEMY", true, true, 0);
                PedTaskController.FromHandle(eddieLowChar).RunTo(new Vector3(-464.9517f, 319.2708f, 12.83579f), true);
            });
        }

        /// <summary>Blinks a corona on every security camera object.</summary>
        private void TickSecurityCameraLights()
        {
            uint camHash = RAGE.AtStringHash("bm_securitycam_01a");
            uint cctvCamHash = RAGE.AtStringHash("p_cctv_1");

            uint r = GET_FRAME_COUNT();

            if (r % 100 == 0)
                lightActive = true;
            else if (r % 300 == 1)
                lightActive = false;

            IVPool objPool = IVPools.GetObjectPool();
            for (int i = 0; i < objPool.Count; i++)
            {
                UIntPtr ptr = objPool.Get(i);

                if (ptr == UIntPtr.Zero)
                    continue;

                int handle = (int)objPool.GetHandle(ptr);

                GET_OBJECT_MODEL(handle, out uint model);

                // bm_securitycam_01a
                if (model == camHash)
                {
                    GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(handle, CameraLightOffset, out Vector3 pos);

                    if (lightActive)
                        DRAW_CORONA(pos, 8f, 1, 1, Color.Green);
                }

                // p_cctv_1
                if (model == cctvCamHash)
                {
                    GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(handle, CCTVCameraLightOffset, out Vector3 pos);
                    GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(handle, CCTVCameraLightOffset2, out Vector3 pos2);
                    GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(handle, CCTVCameraLightOffset3, out Vector3 pos3);

                    if (lightActive)
                    {
                        DRAW_CORONA(pos, 8f, 1, 1, Color.Green);
                        DRAW_CORONA(pos2, 8f, 1, 1, Color.Green);
                        DRAW_CORONA(pos3, 8f, 1, 1, Color.Green);
                    }
                }
            }
        }

        /// <summary>N queues a subtitle that shows three seconds later.</summary>
        private void TickDelayedCallerDemo()
        {
            if (!ImGuiIV.IsKeyPressed(KeyDelayedCallerDemo, false))
                return;

            TheDelayedCaller.Add(TimeSpan.FromSeconds(3), "Main", () =>
            {
                // in here do what you want
                ShowSubtitleMessage("ok!");
            });
        }

        /// <summary>Touches a few wrapper types (handling, player info, weapon info, draw, pad) and toggles the right indicator.</summary>
        private void TickApiSmokeTests()
        {
            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());

            IVVehicle veh = IVVehicle.FromUIntPtr(playerPed.GetVehicle());
            if (veh != null)
            {
                if (IsKeyPressed(Keys.Right))
                {
                    veh.VehicleFlags3.RightIndicator = !veh.VehicleFlags3.RightIndicator;
                }
            }

            // CHandlingDataMgr test
            IVHandlingData handlingData = IVHandlingDataMgr.GetHandlingData(IVHandlingDataMgr.GetHandlingId("BANSHEE")); // Get handling of the BANSHEE

            // CPlayerInfo test
            IVPlayerInfo playerInfo = IVPlayerInfo.GetPlayerInfo(GET_PLAYER_ID());

            // CWeaponInfo test
            IVWeaponInfo weaponInfo = IVWeaponInfo.GetWeaponInfo((uint)eWeaponType.WEAPON_MP5);

            // CDraw test
            IVDraw draw = IVDraw.TheScene;
            if (draw != null)
            {
                IVGlobalScene globalScene = IVGlobalScene.FromUIntPtr(draw.GlobalScene);

                IVViewportGame viewportGame = globalScene.GameViewport;
                if (viewportGame != null)
                {
                    IVViewportData viewportData = viewportGame.Data;
                    RectangleF rect = viewportData.Rect;
                }
            }
        }

        /// <summary>Project Thunder blackout test: keeps the radio switched off.</summary>
        private void TickBlackoutRadio()
        {
            if (IVAudRadioAudioEntity.TheRadioAudioEntity.RadioState == 1 || IVAudRadioAudioEntity.TheRadioAudioEntity.RadioState == 2)
            {
                IVAudRadioAudioEntity.TheRadioAudioEntity.RadioState = 4;
                IVAudRadioAudioEntity.TheRadioAudioEntity.CurrentRadioStationIndexPriority = 254;
                IVAudRadioAudioEntity.TheRadioAudioEntity.CurrentRadioStationIndex = 254;
                IVAudRadioAudioEntity.TheRadioAudioEntity.StationIndex = 254;
            }
        }
    }
}
