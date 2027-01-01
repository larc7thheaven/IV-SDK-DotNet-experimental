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
    public partial class Main
    {
        #region Variables
        public Vector3 ExplosionPos;
        public int ExplosionType;
        private static readonly string[] ExplosionTypeNames = Enum.GetNames(typeof(eExplosion)); // in the order of their values

        [Speed(0.01f)]
        [Range(-1f, 1f)]
        public float ExplosionRange;

        private int checkPointId;
        private ImGuiIV_HexEditorState hexEditorState;
        private int saveSlot;
        private int selectedIndex = 0;
        private List<int> scriptFire = new List<int>();
        // Values edited by the drag/slider widgets in the ImGui test window
        private int widgetInt = 22;
        private int[] widgetInt2 = new int[] { 69, 420 };
        private int[] widgetInt3 = new int[] { 69, 420, 1337 };
        private int[] widgetInt4 = new int[] { 69, 420, 1337, 5000 };

        private float widgetFloat = 22.2f;
        private float[] widgetFloat2 = new float[] { 69.2f, 420.1f };
        private float[] widgetFloat3 = new float[] { 69.2f, 420.1f, 1337.7f };
        private float[] widgetFloat4 = new float[] { 69.2f, 420.1f, 1337.7f, 5000f };
        #endregion

        private void ImGuiTest()
        {
            if (!ImGuiTestOpen)
                return;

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
            ImGuiIV.ColorEdit3("test2", ref color, eImGuiColorEditFlags.Uint8 | eImGuiColorEditFlags.InputRGB);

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

            ImGuiIV.InputText("Input text", ref Text);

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

        private float spinnerRadius = 1f;
        private int spinnerBars = 5;
        private float knobValue;
        private void MainMenu()
        {
            ImGuiIV.Begin("Script Test Window", ref MainMenuOpen, eImGuiWindowFlags.None);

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

            ImGuiIV.CheckBox("Test ImGui Window Open", ref ImGuiTestOpen);
            ImGuiIV.CheckBox("Enable Test ImGui Drawing", ref EnableTestImGuiDraw);


            ImGuiIV.Text("LastCheckpointId: {0}", checkPointId);

            if (ImGuiIV.Button("Create checkpoint"))
            {
                IVPed playerPedNEW = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
                checkPointId = CREATE_CHECKPOINT(0, playerPedNEW.Matrix.Pos.X, playerPedNEW.Matrix.Pos.Y, playerPedNEW.Matrix.Pos.Z, 0f, 0f, 0f, 1f);
            }
            if (ImGuiIV.Button("set position for explosion"))
            {
                IVPed playerPedNEW = IVPed.FromUIntPtr(IVPlayerInfo.FindThePlayerPed());
                ExplosionPos = playerPedNEW.Matrix.Pos;
            }
            ImGuiIV.Combo("explosion type", ref ExplosionType, ExplosionTypeNames);
            ImGuiIV.DragFloat("explosion range", ref ExplosionRange);
            if (ImGuiIV.Button("spawn explosion"))
            {
                NativeWorld.AddExplosion(ExplosionPos, (eExplosion)ExplosionType, ExplosionRange);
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
                scriptFire.Clear();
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

                ImgFilesTest();
                HexEditorTest();

                ImGuiIV.EndTabBar();
            }

            ImGuiIV.End();
        }

        #region Editors
        // Show a value of the game and change it only when the user does
        private static void Edit(string name, float value, Action<float> set)
        {
            if (ImGuiIV.DragFloat(name, ref value))
                set(value);
        }
        private static void Edit(string name, int value, Action<int> set)
        {
            if (ImGuiIV.DragInt(name, ref value))
                set(value);
        }
        private static void EditUInt(string name, uint value, Action<uint> set)
        {
            int signedValue = (int)value;
            if (ImGuiIV.DragInt(name, ref signedValue, 0, int.MaxValue))
                set((uint)signedValue);
        }
        private static void Edit(string name, bool value, Action<bool> set)
        {
            if (ImGuiIV.CheckBox(name, ref value))
                set(value);
        }
        private static void Edit(string name, Vector3 value, Action<Vector3> set)
        {
            if (ImGuiIV.DragFloat3(name, ref value))
                set(value);
        }
        #endregion

        private void IVGameTab()
        {
            if (!ImGuiIV.BeginTabItem("IVGame"))
                return;

            ImGuiIV.Text("Bounds: {0}", IVGame.Bounds);

            ImGuiIV.EndTabItem();
        }
        private void IVRestartTab()
        {
            if (!ImGuiIV.BeginTabItem("IVRestart"))
                return;

            if (ImGuiIV.Button("Save"))
                IVRestart.Save();
            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Load"))
                IVRestart.Load();

            ImGuiIV.Separator();

            EditUInt("ExtraPoliceStationRestartWhenToUse", IVRestart.ExtraPoliceStationRestartWhenToUse, x => IVRestart.ExtraPoliceStationRestartWhenToUse = x);
            Edit("ExtraPoliceStationRestartHeading", IVRestart.ExtraPoliceStationRestartHeading, x => IVRestart.ExtraPoliceStationRestartHeading = x);
            Edit("ExtraPoliceStationRestartCoors", IVRestart.ExtraPoliceStationRestartCoors, x => IVRestart.ExtraPoliceStationRestartCoors = x);

            EditUInt("ExtraHospitalRestartWhenToUse", IVRestart.ExtraHospitalRestartWhenToUse, x => IVRestart.ExtraHospitalRestartWhenToUse = x);
            Edit("ExtraHospitalRestartHeading", IVRestart.ExtraHospitalRestartHeading, x => IVRestart.ExtraHospitalRestartHeading = x);
            Edit("ExtraHospitalRestartCoors", IVRestart.ExtraHospitalRestartCoors, x => IVRestart.ExtraHospitalRestartCoors = x);

            Edit("FadeInAfterNextDeath", IVRestart.FadeInAfterNextDeath, x => IVRestart.FadeInAfterNextDeath = x);
            Edit("OverrideHeading", IVRestart.OverrideHeading, x => IVRestart.OverrideHeading = x);
            Edit("OverridePosition", IVRestart.OverridePosition, x => IVRestart.OverridePosition = x);
            Edit("OverrideRestart", IVRestart.OverrideRestart, x => IVRestart.OverrideRestart = x);

            Edit("PoliceRestartWhenToUse", IVRestart.PoliceRestartWhenToUse, x => IVRestart.PoliceRestartWhenToUse = x);
            Edit("PoliceRestartHeadings", IVRestart.PoliceRestartHeadings, x => IVRestart.PoliceRestartHeadings = x);
            Edit("PoliceRestartPoints", IVRestart.PoliceRestartPoints, x => IVRestart.PoliceRestartPoints = x);

            EditUInt("NumberOfSafehouses", IVRestart.NumberOfSafehouses, x => IVRestart.NumberOfSafehouses = x);
            EditUInt("NumberOfPoliceRestarts", IVRestart.NumberOfPoliceRestarts, x => IVRestart.NumberOfPoliceRestarts = x);
            EditUInt("NumberOfHospitalRestarts", IVRestart.NumberOfHospitalRestarts, x => IVRestart.NumberOfHospitalRestarts = x);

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
        private void IVStreamingTab()
        {
            if (!ImGuiIV.BeginTabItem("IVStreaming"))
                return;

            Edit("DisableStreaming", IVStreaming.DisableStreaming, x => IVStreaming.DisableStreaming = x);
            EditUInt("PedModelBudget", IVStreaming.PedModelBudget, x => IVStreaming.PedModelBudget = x);
            EditUInt("VehicleModelBudget", IVStreaming.VehicleModelBudget, x => IVStreaming.VehicleModelBudget = x);

            ImGuiIV.EndTabItem();
        }
        private void IVVisibilityPluginsTab()
        {
            if (!ImGuiIV.BeginTabItem("IVVisibilityPlugins"))
                return;

            string StipplePath = IVVisibilityPlugins.StipplePath;

            if (ImGuiIV.InputText("StipplePath", ref StipplePath))
            {
                IVVisibilityPlugins.StipplePath = StipplePath;
            }

            Edit("CarLodDistanceMed", IVVisibilityPlugins.CarLodDistanceMed, x => IVVisibilityPlugins.CarLodDistanceMed = x);
            Edit("CarLodDistanceHigh", IVVisibilityPlugins.CarLodDistanceHigh, x => IVVisibilityPlugins.CarLodDistanceHigh = x);

            Edit("PedLodDistanceSlod", IVVisibilityPlugins.PedLodDistanceSlod, x => IVVisibilityPlugins.PedLodDistanceSlod = x);
            Edit("PedLodDistanceVlow", IVVisibilityPlugins.PedLodDistanceVlow, x => IVVisibilityPlugins.PedLodDistanceVlow = x);
            Edit("PedLodDistanceLow", IVVisibilityPlugins.PedLodDistanceLow, x => IVVisibilityPlugins.PedLodDistanceLow = x);
            Edit("PedLodDistanceMed", IVVisibilityPlugins.PedLodDistanceMed, x => IVVisibilityPlugins.PedLodDistanceMed = x);
            Edit("PedInCarLodDistanceHigh", IVVisibilityPlugins.PedInCarLodDistanceHigh, x => IVVisibilityPlugins.PedInCarLodDistanceHigh = x);
            Edit("PedLodDistanceHigh", IVVisibilityPlugins.PedLodDistanceHigh, x => IVVisibilityPlugins.PedLodDistanceHigh = x);

            ImGuiIV.EndTabItem();
        }
        private void IVPcSaveTab()
        {
            if (!ImGuiIV.BeginTabItem("IVPcSave"))
                return;

            ImGuiIV.SliderInt("Save Slot", ref saveSlot, 0, 12);

            if (ImGuiIV.Button("Save"))
                IVPcSave.SaveSlot(saveSlot);
            if (ImGuiIV.Button("Load"))
                IVPcSave.LoadSlot(saveSlot);

            ImGuiIV.EndTabItem();
        }
        private void IVGenericGameStorageTab()
        {
            if (!ImGuiIV.BeginTabItem("IVGenericGameStorage"))
                return;

            string s = IVGenericGameStorage.ValidSaveName;

            if (ImGuiIV.InputText("ValidSaveName", ref s))
            {
                IVGenericGameStorage.ValidSaveName = s;
            }

            ImGuiIV.EndTabItem();
        }
        private void IVStatsTab()
        {
            if (!ImGuiIV.BeginTabItem("IVStats"))
                return;

            string s = IVStats.LastMissionPassedName;

            ImGuiIV.BeginDisabled();
            ImGuiIV.InputText("LastMissionPassedName", ref s);
            ImGuiIV.EndDisabled();

            ImGuiIV.EndTabItem();
        }
        private void IVPlayerInfoTab()
        {
            if (!ImGuiIV.BeginTabItem("IVPlayerInfo"))
                return;

            IVPlayerInfo ptr = IVPlayerInfo.GetPlayerInfo(0);

            if (ptr != null)
                ImGuiIV.Text("Address: {0} ({1})", ptr.GetUIntPtr().ToUInt32().ToString(), ptr.GetUIntPtr().ToUInt32().ToString("X"));

            ImGuiIV.EndTabItem();
        }
        private void IVTimerTab()
        {
            if (!ImGuiIV.BeginTabItem("IVTimer"))
                return;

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
        private void IVWeatherTab()
        {
            if (!ImGuiIV.BeginTabItem("IVWeather"))
                return;

            Edit("ForcedWeatherType", IVWeather.ForcedWeatherType, x => IVWeather.ForcedWeatherType = x);
            Edit("OldWeatherType", IVWeather.OldWeatherType, x => IVWeather.OldWeatherType = x);
            Edit("NewWeatherType", IVWeather.NewWeatherType, x => IVWeather.NewWeatherType = x);
            Edit("InterpolationValue", IVWeather.InterpolationValue, x => IVWeather.InterpolationValue = x);
            Edit("WeatherTypeInList", IVWeather.WeatherTypeInList, x => IVWeather.WeatherTypeInList = x);
            Edit("Rain", IVWeather.Rain, x => IVWeather.Rain = x);

            ImGuiIV.EndTabItem();
        }

        private bool disablePickupGlow;
        private void IVPickupsTab()
        {
            if (!ImGuiIV.BeginTabItem("IVPickups"))
                return;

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
                IVPickups.CreateTemporaryRadarBlipsForPickupsInArea(PlayerPos, tempPickupBlipsRange, tempPickupBlipsType);
            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Remove"))
                IVPickups.RemoveTemporaryRadarBlipsForPickups();

            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("Temporary Radar Blip For Pickup");

            ImGuiIV.TextDisabled("Create temp pickup radar blips options");
            ImGuiIV.DragInt("SelectedPickupIndexToCreateTempBlipFor", ref selectedPickupIndexToCreateTempBlipFor);

            if (ImGuiIV.Button("Create temp blip") && selectedPickupIndexToCreateTempBlipFor >= 0 && selectedPickupIndexToCreateTempBlipFor < IVPickups.Pickups.Length)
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

                handleOfLastCreatedPickup = IVPickups.CreatePickup(PlayerPos + new Vector3(4f, 0f, 0f), pickupRotation, index, pickupType, true, false, createBlipForPickup, 0, 1, 0);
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
        private void IVPhoneTab()
        {
            if (!ImGuiIV.BeginTabItem("IVPhone"))
                return;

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
        private void IVPadTab()
        {
            if (!ImGuiIV.BeginTabItem("IVPad"))
                return;

            IVPad pad = IVPad.GetPad();

            for (int i = 0; i < pad.Values.Length; i++)
            {
                IVPadValues values = pad.Values[i];
                ePadControls e = (ePadControls)i;

                ImGuiIV.TextUnformatted("{0} ({1}): {2}", i, e, values.CurrentValue);
            }

            ImGuiIV.EndTabItem();
        }
        private void IVPoolsTab()
        {
            if (!ImGuiIV.BeginTabItem("IVPools"))
                return;

            DrawPedIntelligencePool();

            ImGuiIV.EndTabItem();
        }
        private static void DrawPedIntelligencePool()
        {
            if (!ImGuiIV.TreeNode("PedIntelligence Pool"))
                return;

            IVPool pool = IVPools.GetPedIntelligencePool();
            for (int i = 0; i < pool.Count; i++)
            {
                UIntPtr ptr = pool.Get(i);

                if (ptr != UIntPtr.Zero && ImGuiIV.TreeNode(string.Format("{0}##PedIntelligencePool", i)))
                {
                    DrawPedIntelligence(IVPedIntelligence.FromUIntPtr(ptr), i);
                    ImGuiIV.TreePop();
                }
            }

            ImGuiIV.TreePop();
        }
        private static void DrawPedIntelligence(IVPedIntelligence pedIntelligence, int index)
        {
            ImGuiIV.TextUnformatted("OwnerPed: {0}", pedIntelligence.OwnerPed.ToUInt32().ToString("X"));
            ImGuiIV.TextUnformatted("SenseRange1: {0}", pedIntelligence.SenseRange1);
            ImGuiIV.TextUnformatted("SenseRange2: {0}", pedIntelligence.SenseRange2);

            IVPedTasks tasks = pedIntelligence.Tasks;
            if (tasks == null || !ImGuiIV.TreeNode(string.Format("Tasks##PedIntelligenceTasksPool_{0}", index)))
                return;

            DrawTasks("Primary Tasks", tasks.PrimaryTasks);
            DrawTasks("Secondary Tasks", tasks.SecondaryTasks);
            DrawTasks("Movement Tasks", tasks.MovementTasks);

            ImGuiIV.TreePop();
        }
        /// <summary>A checkbox for every flag, which changes it in the game.</summary>
        /// <param name="flags">One of the flag objects of a ped or vehicle.</param>
        private static void DrawFlags(string title, object flags)
        {
            if (!ImGuiIV.TreeNode(title))
                return;

            foreach (PropertyInfo flag in flags.GetType().GetProperties())
            {
                if (flag.PropertyType != typeof(bool))
                    continue;

                bool value = (bool)flag.GetValue(flags);
                if (ImGuiIV.CheckBox(flag.Name, ref value))
                    flag.SetValue(flags, value);
            }

            ImGuiIV.TreePop();
        }
        private static void DrawPedTasks(IVPed ped)
        {
            if (!ImGuiIV.TreeNode("Tasks"))
                return;

            IVPedTasks tasks = ped.PedIntelligence.Tasks;
            DrawTaskNodes("Movement", tasks.MovementTasks);
            DrawTaskNodes("Secondary", tasks.SecondaryTasks);
            DrawTaskNodes("Primary", tasks.PrimaryTasks);

            ImGuiIV.TreePop();
        }
        private static void DrawTaskNodes(string kind, IVTask[] tasks)
        {
            if (!ImGuiIV.TreeNode(kind + "Tasks"))
                return;

            for (int i = 0; i < tasks.Length; i++)
            {
                IVTask task = tasks[i];

                if (task == null || !ImGuiIV.TreeNode(string.Format("{0} Task #{1}", kind, i)))
                    continue;

                ImGuiIV.TextUnformatted("IsSimple: {0}", task.IsSimple());
                ImGuiIV.TextUnformatted("Type: {0} ({1})", task.GetTaskType(), (eTask)task.GetTaskType());
                ImGuiIV.TreePop();
            }

            ImGuiIV.TreePop();
        }
        private static void DrawTasks(string title, IVTask[] tasks)
        {
            ImGuiIV.SeparatorText(title);

            for (int i = 0; i < tasks.Length; i++)
            {
                IVTask task = tasks[i];

                if (task != null)
                    ImGuiIV.TextUnformatted("{0} - IsSimple: {1}, Type: {2}", i, task.IsSimple(), task.GetTaskType());
            }
        }
        private void CurrentPlayerPed(UIntPtr playerPedPtr)
        {
            if (playerPedPtr == UIntPtr.Zero)
                return;

            IVPed playerPed = IVPed.FromUIntPtr(playerPedPtr);

            if (!ImGuiIV.BeginTabItem("CurrentPlayerPed"))
                return;

            ImGuiIV.Text("PTR: {0}", playerPedPtr.ToUInt32().ToString("X"));

            DrawFlags("PedFlags", playerPed.PedFlags);
            DrawFlags("PedFlags2", playerPed.PedFlags2);
            DrawFlags("PedFlags3", playerPed.PedFlags3);
            DrawFlags("PedFlags4", playerPed.PedFlags4);

            DrawPedTasks(playerPed);

            ImGuiIV.EndTabItem();
        }
        private void CurrentVehicleTab(UIntPtr playerPedPtr)
        {
            if (playerPedPtr == UIntPtr.Zero)
                return;

            IVPed playerPed = IVPed.FromUIntPtr(playerPedPtr);

            if (playerPed.GetVehicle() == UIntPtr.Zero)
                return;

            IVVehicle veh = IVVehicle.FromUIntPtr(playerPed.GetVehicle());

            if (!ImGuiIV.BeginTabItem("CurrentVehicle"))
                return;

            int vehicleHandle = veh.GetHandle();

            ImGuiIV.Text("Address: {0}", veh.GetUIntPtr());
            ImGuiIV.Text("Handle: {0}", vehicleHandle);

            ImGuiIV.Spacing();

            DrawFlags("VehicleFlags", veh.VehicleFlags);
            DrawFlags("VehicleFlags2", veh.VehicleFlags2);
            DrawFlags("VehicleFlags3", veh.VehicleFlags3);
            DrawFlags("VehicleFlags4", veh.VehicleFlags4);

            ImGuiIV.EndTabItem();
        }

        private void DummyPedFlagsTab()
        {
            if (dummyPed == null)
                return;

            if (!ImGuiIV.BeginTabItem("DummyPedFlags"))
                return;

            if (ImGuiIV.Button("Set as mission char"))
            {
                SET_CHAR_AS_MISSION_CHAR(dummyPed.GetHandle());
            }
            if (ImGuiIV.Button("no longer needed"))
            {
                MARK_CHAR_AS_NO_LONGER_NEEDED(dummyPed.GetHandle());
            }

            DrawFlags("PedFlags", dummyPed.PedFlags);
            DrawFlags("PedFlags2", dummyPed.PedFlags2);
            DrawFlags("PedFlags3", dummyPed.PedFlags3);
            DrawFlags("PedFlags4", dummyPed.PedFlags4);

            DrawPedTasks(dummyPed);

            ImGuiIV.EndTabItem();
        }

        private void ImgFilesTest()
        {
            if (!ImGuiIV.BeginTabItem("ImgFile"))
                return;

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
        private void HexEditorTest()
        {
            if (!ImGuiIV.BeginTabItem("HexEditor"))
                return;

            hexEditorState.Bytes = ImGuiIV.GetIO().ImGuiIOPtr;
            hexEditorState.MaxBytes = Marshal.SizeOf<ImGuiIV_IO>() + 0x1000;

            ImGuiIV.BeginHexEditor("test", hexEditorState);
            ImGuiIV.EndHexEditor();

            ImGuiIV.EndTabItem();
        }

        public bool ShowPickups;
        public float ShowPickupsAtDistance = 50f;
        private void ShowPickupsInWorld(ImGuiIV_DrawingContext ctx)
        {
            IVPickup[] arr = IVPickups.Pickups;

            for (int i = 0; i < arr.Length; i++)
            {
                IVPickup pickup = arr[i];

                if (Vector3.Distance(PlayerPos, pickup.Position) > ShowPickupsAtDistance)
                    continue;

                Vector2 screenPos = NativeDrawing.CoordToScreen(pickup.Position);

                ImGuiIV.SetNextWindowPos(screenPos);
                if (ImGuiIV.Begin(string.Format("Pickup {0}", i), eImGuiWindowFlags.AlwaysAutoResize, eImGuiWindowFlagsEx.NoMouseEnable))
                {
                    if (ImGuiIV.Button("Destroy"))
                    {
                        IVGame.Console.PrintWarning(string.Format("Pickup {0} Destroy returned: {1} (MemAddr: {2})", i, pickup.Destroy(), pickup.GetUIntPtr()));
                    }
                    else
                    {
                        DrawPickup(pickup, i);
                    }
                }

                ImGuiIV.End();
            }
        }
        private static void DrawPickup(IVPickup pickup, int index)
        {
            ImGuiIV.TextColored(Color.Yellow, "MemAddr: {0}", pickup.GetUIntPtr().ToUInt32().ToString("X"));

            ImGuiIV.TextUnformatted("field_0: {0}", pickup.field_0);
            ImGuiIV.TextUnformatted("WorldObject: {0}", pickup.WorldObject);
            ImGuiIV.TextUnformatted("field_8: {0}", pickup.field_8);
            ImGuiIV.TextUnformatted("RoomKey: {0}", pickup.RoomKey);
            ImGuiIV.TextUnformatted("Blip: {0}", pickup.Blip);
            ImGuiIV.TextUnformatted("Position: {0}", pickup.Position);
            ImGuiIV.TextUnformatted("Type: {0} ({1})", pickup.Type, (ePickupType)pickup.Type);

            byte type = IVPickups.GetTypeOfPickup(index);
            ImGuiIV.TextUnformatted("Type (Gotten from function): {0} ({1})", type, (ePickupType)type);
        }
    }
}
