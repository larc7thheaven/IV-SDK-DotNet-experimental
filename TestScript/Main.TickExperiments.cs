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
    // Experiments that used to sit after early "return;" statements in Main_Tick.
    // Each one is off by default and can be switched on from the script's inspector
    // (the Experiment* fields below) instead of editing the code.
    public partial class Main
    {
        [Separator("Tick experiments (off by default)")]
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

        private void SetSyncedAddress(string address)
        {
            syncedSettings.Address = new char[HostSyncedSettings.AddressLength];

            // The marshaled array is fixed-size; longer input used to throw IndexOutOfRangeException.
            int length = Math.Min(address.Length, HostSyncedSettings.AddressLength);
            for (int i = 0; i < length; i++)
                syncedSettings.Address[i] = address[i];
        }

        /// <summary>Shows the audible music track name and the player's max armour as subtitles.</summary>
        private void TickHudDebugSubtitles()
        {
            uint trackId = GET_AUDIBLE_MUSIC_TRACK_TEXT_ID();

            if (trackId > 1)
            {
                string label = string.Format("TM_82_{0}", trackId);

                if (DOES_TEXT_LABEL_EXIST(label))
                    ShowSubtitleMessage(GET_STRING_FROM_TEXT_FILE(label));
            }

            GET_PLAYER_MAX_ARMOUR((int)GET_PLAYER_ID(), out uint maxArmour);
            ShowSubtitleMessage(maxArmour.ToString());
        }

        /// <summary>N prints the handle of every ped in the pool to the console.</summary>
        private void TickPedPoolLogging()
        {
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_N, false))
            {
                // log peds
                IVGame.Console.Print("- - - - PEDS - - - -");
                IVPool ivpedpool = IVPools.GetPedPool();
                for (int i = 0; i < ivpedpool.Count; i++)
                {
                    UIntPtr ptr = ivpedpool.Get(i);

                    if (ptr == UIntPtr.Zero)
                        continue;

                    if (ptr == IVPlayerInfo.FindThePlayerPed())
                        IVGame.Console.PrintEx("Handle: {0} (PLAYER)", ivpedpool.GetIndex(ptr));
                    else
                        IVGame.Console.PrintEx("Handle: {0}", ivpedpool.GetIndex(ptr));
                }
            }
        }

        /// <summary>In the fake network session, stops the stock MP scripts; M spawns/aims a dummy ped.</summary>
        private void TickNetworkSessionTakeover()
        {
            if (isNetworkSession)
            {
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
                        dummyPed = NativeWorld.SpawnPed("M_Y_GTRI_LO_02", playerPos + new Vector3(3f, 0f, 0f), out int h, false);
                        GIVE_WEAPON_TO_CHAR(h, (int)eWeaponType.WEAPON_PISTOL, 9999, true);
                    }
                    else
                    {
                        _TASK_AIM_GUN_AT_COORD(dummyPed.GetHandle(), playerPos.X, playerPos.Y, playerPos.Z + 20f, 1000);
                    }
                }
            }
        }

        /// <summary>Shows who killed the player in a network game.</summary>
        private void TickNetworkKillerNotice()
        {
            if (IVNetwork.IsNetworkGameRunning())
            {
                int networkKillerOfPlayer = FIND_NETWORK_KILLER_OF_PLAYER((int)GET_PLAYER_ID());

                if (networkKillerOfPlayer != (int)GET_PLAYER_ID())
                {
                    if (IS_PLAYER_DEAD((int)GET_PLAYER_ID()))
                        ShowSubtitleMessage("{0} killed you!", GET_PLAYER_NAME(networkKillerOfPlayer));
                }
            }
        }

        /// <summary>Tracks whether the last mission was passed or failed via the mission stats.</summary>
        private void TickMissionOutcomeTracking()
        {
            if (GET_MISSION_FLAG())
            {
                wasOnMission = true;
                storedPassedMissions = GET_INT_STAT((int)eIntStatistic.STAT_MISSIONS_PASSED);
                storedFailedMissions = GET_INT_STAT((int)eIntStatistic.STAT_MISSIONS_FAILED);
            }
            else
            {
                if (wasOnMission)
                {
                    completedMission = true;

                    if (storedFailedMissions != GET_INT_STAT((int)eIntStatistic.STAT_MISSIONS_FAILED))
                        failedMission = true;
                }
                else
                {
                    // Reset all
                    wasOnMission = false;
                    completedMission = false;
                    failedMission = false;
                }
            }
        }

        /// <summary>Draws a red laser cone from the player's weapon and shows the current vehicle pointer.</summary>
        private void TickWeaponLaserPointer()
        {
            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
            if (playerPed.Vehicle != UIntPtr.Zero)
            {
                IVVehicle v = IVVehicle.FromUIntPtr(playerPed.Vehicle);

                ShowSubtitleMessage("{0} - {1}", v.GetUIntPtr().ToUInt32().ToString("X"), (v.GetUIntPtr().ToUInt32() + 8).ToString("X"));
            }

            // player flashlight AND lazer pointer
            if (playerPed.WeaponData.WeaponObject != null)
            {
                int weaponObjHandle = playerPed.WeaponData.WeaponObject.GetHandle();

                GET_OBJECT_MODEL(weaponObjHandle, out uint weaponObjModel);
                GET_MODEL_DIMENSIONS(weaponObjModel, out Vector3 min, out Vector3 max);

                GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObjHandle, new Vector3(max.X - 0.085f, 0f, max.Z / 2f), out Vector3 offset1);
                GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObjHandle, target, out Vector3 offset2);

                if (debugCorona)
                {
                    DRAW_CORONA(offset1, 20f, 0, 0f, Color.Red);
                    DRAW_CORONA(offset2, 20f, 0, 0f, Color.Blue);
                }

                GET_INTERIOR_FROM_CHAR(playerChar, out int inter);

                LightHelper.DrawLightCone(offset1, Vector3.Normalize(offset2 - offset1), Color.Red, Intensity, Range * 1f, innerConeAngle, volConeAngle, volIntensity, volScale, 0, 0, inter, playerPed.GetUIntPtr().ToUInt32());
            }
        }

        /// <summary>Registers a client broadcast struct (K), frees it (L), writes to it (N) and shows its values.</summary>
        private void TickClientBroadcastExperiment()
        {
            if (IVNetwork.IsNetworkGameRunning())
            {
                if (!clientBroadcastRegistered)
                {
                    // Register network struct
                    if (!clientTransmissionHandle.IsAllocated)
                    {
                        clientTransmission = new ClientBroadcastBlock()
                        {
                            Size = 32,
                            Values = new ClientBroadcastValue[32]
                        };

                        for (int i = 0; i < clientTransmission.Values.Length; i++)
                        {
                            clientTransmission.Values[i] = new ClientBroadcastValue { Value = 0 };
                        }

                        int size = Marshal.SizeOf(clientTransmission);
                        IVGame.Console.PrintErrorEx("clientTransmission Size: {0}", size);
                        byte[] buffer = new byte[size];

                        // TOOD: Try with Marshal.AllocHGlobal instead of GCHandle

                        clientTransmissionHandle = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                        Marshal.StructureToPtr(clientTransmission, clientTransmissionHandle.AddrOfPinnedObject(), false);
                        REGISTER_CLIENT_BROADCAST_VARIABLES(clientTransmissionHandle.AddrOfPinnedObject(), size / 4, 5);
                    }

                    clientBroadcastRegistered = true;
                }
            }

            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_K, false))
            {
                if (IVNetwork.IsNetworkGameRunning())
                {
                    // Register network struct
                    if (!clientTransmissionHandle.IsAllocated)
                    {
                        clientTransmission = new ClientBroadcastBlock();
                        clientTransmission.Size = 32;
                        clientTransmission.Values = new ClientBroadcastValue[32];

                        int size = Marshal.SizeOf(clientTransmission);
                        IVGame.Console.PrintErrorEx("clientTransmission Size: {0}", size);
                        byte[] buffer = new byte[size];

                        clientTransmissionHandle = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                        Marshal.StructureToPtr(clientTransmission, clientTransmissionHandle.AddrOfPinnedObject(), false);
                        REGISTER_CLIENT_BROADCAST_VARIABLES(clientTransmissionHandle.AddrOfPinnedObject(), size / 4, 29);
                    }

                    ShowSubtitleMessage("registered client struct");
                }
                else
                {
                    ShowSubtitleMessage("cannot register client struct: network game not running");
                }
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

        /// <summary>Registers host and client broadcast variables and toggles them with K/J/L/M.</summary>
        private void TickHostBroadcastExperiment()
        {
            if (IVNetwork.IsNetworkGameRunning())
            {
                if (!hostBroadcastRegistered)
                {
                    // Host
                    {
                        // Definitely much more laborious then when doing it in C++ but it worked!
                        syncedSettings = new HostSyncedSettings
                        {
                            SpawnLightning = false,
                            SpawnPosX = 0.0f,
                            SpawnPosY = 0.0f,
                            SpawnPosZ = 0.0f
                        };

                        int size = Marshal.SizeOf(syncedSettings);
                        byte[] buffer = new byte[size];

                        // Allocate and pin memory for the struct using GCHandle
                        //syncedSettingsHandle = GCHandle.Alloc(syncedSettings, GCHandleType.Pinned);
                        syncedSettingsHandle = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                        Marshal.StructureToPtr(syncedSettings, syncedSettingsHandle.AddrOfPinnedObject(), false);

                        // Call the unmanaged function
                        REGISTER_HOST_BROADCAST_VARIABLES(syncedSettingsHandle.AddrOfPinnedObject(), Marshal.SizeOf(typeof(HostSyncedSettings)) / 4, 5);
                    }

                    // Client
                    {
                        clientSettings = new ClientSyncedSettings
                        {
                            Values = new ClientSyncedValue[ClientSyncedSettings.MaxPlayers]
                        };

                        int size = Marshal.SizeOf(clientSettings);
                        byte[] buffer = new byte[size];

                        // Allocate and pin memory for the struct using GCHandle
                        //clientSettingsHandle = GCHandle.Alloc(clientSettings, GCHandleType.Pinned);
                        clientSettingsHandle = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                        Marshal.StructureToPtr(clientSettings, clientSettingsHandle.AddrOfPinnedObject(), false);

                        // Call the unmanaged function
                        REGISTER_CLIENT_BROADCAST_VARIABLES(clientSettingsHandle.AddrOfPinnedObject(), size / 4, 5);
                    }

                    hostBroadcastRegistered = true;
                }

                // Set new host value
                if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_K, false))
                {
                    // Modify value of struct
                    syncedSettings.SpawnLightning = true;
                    syncedSettings.SpawnPosX = 2.65f;
                    syncedSettings.SpawnPosY = 9.99f;
                    syncedSettings.SpawnPosZ = 57.57f;

                    SetSyncedAddress("192.168.2.138:8000");

                    syncedSettings.Pos = Vector3.One;

                    // Copy the struct to the allocated unmanaged memory
                    Marshal.StructureToPtr(syncedSettings, syncedSettingsHandle.AddrOfPinnedObject(), false);
                }
                if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_J, false))
                {
                    // Modify value of struct
                    syncedSettings.SpawnLightning = false;

                    // Copy the struct to the allocated unmanaged memory
                    Marshal.StructureToPtr(syncedSettings, syncedSettingsHandle.AddrOfPinnedObject(), false);
                }

                // Set new client values
                if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_L, false))
                {
                    // Modify all client variables
                    for (int i = 0; i < 32; i++)
                    {
                        unsafe { clientSettings.Values[i].Value = 69; }
                    }

                    // Copy the struct to the allocated unmanaged memory
                    Marshal.StructureToPtr(clientSettings, clientSettingsHandle.AddrOfPinnedObject(), false);

                    SEND_CLIENT_BROADCAST_VARIABLES_NOW();
                }
                // reset client values
                if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_M, false))
                {
                    // Modify all client variables
                    for (int i = 0; i < 32; i++)
                    {
                        unsafe { clientSettings.Values[i].Value = 0; }
                    }

                    // Copy the struct to the allocated unmanaged memory
                    Marshal.StructureToPtr(clientSettings, clientSettingsHandle.AddrOfPinnedObject(), false);

                    SEND_CLIENT_BROADCAST_VARIABLES_NOW();
                }

                // Get host value
                HostSyncedSettings retrievedHostStruct = Marshal.PtrToStructure<HostSyncedSettings>(syncedSettingsHandle.AddrOfPinnedObject());
                ClientSyncedSettings retrievedClientStruct = Marshal.PtrToStructure<ClientSyncedSettings>(clientSettingsHandle.AddrOfPinnedObject());

                unsafe
                {
                    if (retrievedHostStruct.SpawnLightning)
                    {
                        if (!wasSpawned)
                        {
                            ShowSubtitleMessage("SPAWN NOW!");
                            wasSpawned = true;
                        }
                    }
                    else
                    {
                        wasSpawned = false;
                    }
                }
            }
            else
            {
                if (syncedSettingsHandle.IsAllocated)
                    syncedSettingsHandle.Free();
                if (clientSettingsHandle.IsAllocated)
                    clientSettingsHandle.Free();
                hostBroadcastRegistered = false;
            }
        }

        /// <summary>Draws weapon flashlights for cops and the player, fading the volumetric light with fog.</summary>
        private void TickFlashlights()
        {
            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());

            // Load flashlight txd
            if (flashlightTxd == 0)
                flashlightTxd = LOAD_TXD("flashlight");

            int slot = IVTxdStore.FindTxdSlot("flashlight");
            float volumetricLightIntensity = 0f;

            eWeather oldWeatherType = (eWeather)IVWeather.OldWeatherType;
            eWeather newWeatherType = (eWeather)IVWeather.NewWeatherType;

            if (oldWeatherType == eWeather.WEATHER_FOGGY && newWeatherType == eWeather.WEATHER_FOGGY)
            {
                // Weather is currently foggy
                volumetricLightIntensity = flashlightTargetVolIntensity;
            }
            else
            {
                // Weather is not currently foggy. Check if fogginess is going away or coming.
                if (oldWeatherType != eWeather.WEATHER_FOGGY && newWeatherType == eWeather.WEATHER_FOGGY)
                {
                    // fog is coming
                    volumetricLightIntensity = Lerp(0f, flashlightTargetVolIntensity, IVWeather.InterpolationValue);
                }
                else if (oldWeatherType == eWeather.WEATHER_FOGGY && newWeatherType != eWeather.WEATHER_FOGGY)
                {
                    // fog is going away
                    volumetricLightIntensity = Lerp(flashlightTargetVolIntensity, 0f, IVWeather.InterpolationValue);
                }
            }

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

                if (ped.WeaponData.WeaponObject != null)
                {
                    int weaponObjHandle = ped.WeaponData.WeaponObject.GetHandle();

                    if (weaponObjHandle != 0)
                    {
                        if (DOES_OBJECT_EXIST(weaponObjHandle))
                        {
                            GET_OBJECT_MODEL(weaponObjHandle, out uint weaponObjModel);
                            GET_MODEL_DIMENSIONS(weaponObjModel, out Vector3 min, out Vector3 max);

                            GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObjHandle, new Vector3(max.X, 0f, 0f), out Vector3 offset1);
                            GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObjHandle, target, out Vector3 offset2);

                            float volumetricScale = 1f;

                            if (IVWorld.ProcessLineOfSight(offset1, offset2, out IVLineOfSightResults res, 2))
                                volumetricScale = Vector3.Distance(offset1, res.EndPosition) / target.X;

                            GET_INTERIOR_AT_COORDS(offset1, out int inter);

                            LightHelper.DrawLightCone(offset1, Vector3.Normalize(offset2 - offset1), Color.White, Intensity, Range, innerConeAngle, volConeAngle, volumetricLightIntensity, volumetricScale, slot, (int)RAGE.AtStringHash("torch2"), inter, ptr.ToUInt32());
                        }
                    }
                }
            }

            // player flashlight AND lazer pointer
            if (playerPed.WeaponData.WeaponObject != null && enablePlayerFlashlight)
            {
                int weaponObjHandle = playerPed.WeaponData.WeaponObject.GetHandle();

                GET_OBJECT_MODEL(weaponObjHandle, out uint weaponObjModel);
                GET_MODEL_DIMENSIONS(weaponObjModel, out Vector3 min, out Vector3 max);

                GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObjHandle, new Vector3(max.X - 0.085f, 0f, max.Z / 2f), out Vector3 offset1);
                GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(weaponObjHandle, target, out Vector3 offset2);

                if (debugCorona)
                {
                    DRAW_CORONA(offset1, 20f, 0, 0f, Color.Red);
                    DRAW_CORONA(offset2, 20f, 0, 0f, Color.Blue);
                }

                float volumetricScale = 1f;

                if (IVWorld.ProcessLineOfSight(offset1, offset2, out IVLineOfSightResults res, 2))
                    volumetricScale = Vector3.Distance(offset1, res.EndPosition) / target.X;

                GET_INTERIOR_FROM_CHAR(playerChar, out int inter);

                LightHelper.DrawLightCone(offset1, Vector3.Normalize(offset2 - offset1), Color.White, Intensity, Range * volumetricScale, innerConeAngle, volConeAngle, volumetricLightIntensity, volumetricScale, slot, (int)RAGE.AtStringHash("torch2"), inter, playerPed.GetUIntPtr().ToUInt32());
            }
        }

        /// <summary>K plays a GPS bong and speaks a bus stop announcement with the street name.</summary>
        private void TickBusStopAnnouncement()
        {
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_K, false))
            {
                if (level1_limo != 0)
                {
                    MARK_OBJECT_AS_NO_LONGER_NEEDED(level1_limo);
                    DELETE_OBJECT(ref level1_limo);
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

                        string streetName = NativeWorld.GetStreetName(playerPos).Replace("St", "Street").Replace("Ave", "Avenue").Replace("RD", "Road");
                        synthesizer.Speak(string.Format("We're approaching the last stop, please make sure you have all your belongings.", streetName));
                        synthesizer.Speak(string.Format("The next stop is, {0}.", streetName));
                    }

                    return null;
                });
            }
        }

        /// <summary>Scripted sequence near the subway: Eddie Low knocks the player onto the tracks.</summary>
        private void TickEddieLowAmbush()
        {
            IVPed playerPed = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());

            bool isPlayerInStartArea =      IS_CHAR_IN_AREA_3D(playerChar, -507.9793f, 324.5941f, 6f, -503.9132f, 318.3172f, 10f, false);
            bool isPlayerInTriggerArea =    IS_CHAR_IN_AREA_3D(playerChar, -502.9015f, 320.2921f, 6f, -501.8107f, 317.7676f, 10f, false);

            if (isPlayerInStartArea)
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
            else
            {
                if (isPlayerInTriggerArea)
                {
                    // Player reached trigger area, now do eddie low stuff
                    if (eddieLowChar == 0)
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

                        // Create task controller for this ped
                        PedTaskController eddieTaskController = PedTaskController.FromHandle(eddieLowChar);

                        // Tell eddie to go behind the player
                        eddieTaskSequence = new NativeTaskSequence();
                        eddieTaskSequence.AddTask.RunTo(playerBehindPos, true);
                        eddieTaskSequence.AddTask.TurnTo(playerPed);
                        eddieTaskSequence.AddTask.FightAgainst(playerPed, 2100);
                        eddieTaskSequence.Perform(eddieLowChar);

                        // reset // 25
                        TheDelayedCaller.Add(TimeSpan.FromSeconds(25d), "Main", () =>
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
                        });
                    }
                }
            }

            if (eddieLowChar != 0 && eddieTaskSequence != null)
            {
                int progress = eddieTaskSequence.GetProgress();

                if (progress == 1)
                {
                    SAY_AMBIENT_SPEECH(eddieLowChar, "WAIT_FOR_ME", false, true, 0);

                    eddieCamera.Position = new Vector3(-497.451f, 323.285f, 8.083f);
                    eddieCamera.Rotation = new Vector3(-8.540f, 0f, 125.387f);

                    // Play look back anim
                    PedAnimationController playerAnimController = playerPed.GetAnimationController();

                    if (!playerAnimController.IsPlaying("reaction@male_flee", "back"))
                        playerAnimController.Play("reaction@male_flee", "back", 2.5f);
                }

                if (!skipDamageBoneCheck && GET_CHAR_LAST_DAMAGE_BONE(playerChar, out int boneIndex))
                {
                    SWITCH_PED_TO_RAGDOLL(playerChar, 10000, -1, false, true, true, false);
                    playerPed.ApplyForce(new Vector3(0, 0f, -1f));

                    DO_SCREEN_FADE_OUT(600);

                    if (!HAVE_ANIMS_LOADED("injured"))
                        REQUEST_ANIMS("injured");

                    TheDelayedCaller.Add(TimeSpan.FromSeconds(3d), "Main", () =>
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
                    });

                    CLEAR_CHAR_LAST_DAMAGE_BONE(playerChar);
                    skipDamageBoneCheck = true;
                }
            }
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

                int handle = (int)objPool.GetIndex(ptr);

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
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_N, false))
            {
                TheDelayedCaller.Add(TimeSpan.FromSeconds(3), "Main", () =>
                {
                    // in here do what you want
                    ShowSubtitleMessage("ok!");
                });
            }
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

            // CPad test
            IVPad pad = IVPad.GetPad();
            if (pad != null)
            {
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
