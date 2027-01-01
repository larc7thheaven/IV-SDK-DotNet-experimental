#if DEBUG
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Classes;
using Manager.Classes.Threading;
using Manager.Managers;
using Manager.ScriptHookDotNet;

namespace Manager.UI.ManagerTabs
{
    /// <summary>Internal states, only in debug builds.</summary>
    internal static class DebugTab
    {

        private static string shdnMessageContent;
        private static int shdnMessageTimeMS;
        private static bool showCachedEntitiesWithOwnerOnly;
        private static int shownCachedEntityType; // 0: all
        private static string zoneInfoLabel, zoneTextLabel;
        private static Vector3 zoneMin, zoneMax;
        public static void Draw(IntPtr devicePtr)
        {
            if (!ImGuiIV.BeginTabItem("DEBUG"))
                return;

            DrawThreadsNode();
            DrawIVSDKDotNetNode();
            DrawSHDNNode();
            DrawGameNode();
            DrawImGuiNode(devicePtr);
            DrawFileCacheNode();
            DrawMinHookNode();

            ImGuiIV.EndTabItem();
        }
        private static void DrawThreadsNode()
        {
            if (!ImGuiIV.TreeNode("Threads"))
                return;

            ImGuiIV.SeparatorText("Game Thread IDs");

            foreach (KeyValuePair<GameThread, ThreadData> pairs in ThreadManager.GetDataOfGameThreads())
            {
                ImGuiIV.TextUnformatted("{0} - ID: {1}, TlsContext: {2}", pairs.Key, pairs.Value.ThreadID, pairs.Value.TlsContext);
            }

            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("Managed Threads");

            NetThread[] activeThreads = ThreadManager.GetActiveThreads();
            ImGuiIV.TextUnformatted("Active Threads: {0}", activeThreads.Length);

            for (int i = 0; i < activeThreads.Length; i++)
            {
                NetThread thread = activeThreads[i];

                if (ImGuiIV.TreeNode(string.Format("Thread #{0} - {1}", thread.ThreadId, thread.ThreadName)))
                {
                    if (ImGuiIV.Button("Try shutdown (Request cancellation)"))
                    {
                        thread.TryShutdown();
                    }

                    ImGuiIV.Spacing(2);
                    ImGuiIV.TextDisabled("Details");
                    ImGuiIV.TextUnformatted("ID: {0}", thread.ThreadId);
                    ImGuiIV.TextUnformatted("Name: {0}", thread.ThreadName);
                    ImGuiIV.TextUnformatted("Type: {0}", thread.GetType().Name);

                    ImGuiIV.Spacing();
                    ImGuiIV.TextDisabled("States");
                    ImGuiIV.TextUnformatted("ThreadState: {0}", thread.ThreadState);
                    ImGuiIV.TextUnformatted("IsRunning: {0}", thread.IsRunning);
                    ImGuiIV.TextUnformatted("IsInLoop: {0}", thread.IsInLoop);
                    ImGuiIV.TextUnformatted("IsTicking: {0}", thread.IsTicking);
                    ImGuiIV.TextUnformatted("WasShutdownRequested: {0}", thread.WasShutdownRequested);
                    ImGuiIV.TreePop();
                }
            }

            ImGuiIV.Spacing(3);
            ImGuiIV.TreePop();
        }

        private static void DrawIVSDKDotNetNode()
        {
            if (!ImGuiIV.TreeNode("IVSDKDotNet"))
                return;

            // General Debug
            ImGuiIV.SeparatorText("Debug");
            ImGuiIV.CheckBox("Disable Key Events", ref Config.DisableKeyEvents);
            ImGuiIV.CheckBox("Allow Write To Debug Output", ref Config.AllowWriteToDebugOutput);
            ImGuiIV.TextUnformatted("Console Log Items: {0}", Logger.GetLogItems().Count);
            ImGuiIV.TextUnformatted("Last Console Command: {0}", ConsoleUI.GetLastConsoleCommand());

            // Lists
            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("Lists");
            ImGuiIV.TextUnformatted("Active Scripts: {0}", ScriptManager.GetActiveScriptsCount());
            ImGuiIV.TextUnformatted("Action Queue: {0}", ThreadManager.GetMainThreadActionQueueCount());
            ImGuiIV.TextUnformatted("Active Tasks: {0}", TaskManager.GetActiveTasksCount());
            ImGuiIV.TextUnformatted("Delayed Actions: {0}", DelayedActionManager.GetDelayedActionsCount());

            ImGuiIV.TreePop();
        }

        private static void DrawSHDNNode()
        {
            if (!ImGuiIV.TreeNode("ScriptHookDotNet"))
                return;

            ImGuiIV.SeparatorText("Debug");
            ImGuiIV.CheckBox("Enable Verbose Logging", ref SHDNManager.EnableVerboseLogging);
            ImGuiIV.CheckBox("Enable Native Call Logging", ref SHDNManager.NativeCallLoggingEnabled);

            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("Current Running Scripts (render thread)");
            foreach (GTA.ScriptEvent scriptEvent in Enum.GetValues(typeof(GTA.ScriptEvent)))
            {
                GTA.Script current = SHDNManager.GetCurrentScript(scriptEvent);
                ImGuiIV.TextUnformatted("Current {0} script: {1}", scriptEvent, current != null ? current.GUID : Guid.Empty);
            }

            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("Testing");

            ImGuiIV.TextDisabled("Message");
            ImGuiIV.InputText("shdnMessageContent", ref shdnMessageContent);
            ImGuiIV.DragInt("shdnMessageTimeMS", ref shdnMessageTimeMS);
            if (ImGuiIV.Button("Set message"))
                Main.Instance.SHDN_ShowMessage(shdnMessageContent, shdnMessageTimeMS);

            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("ContentCache");
            ImGuiIV.TextUnformatted("Current Cached Entity Count: {0}", SHDNContentCacheManager.GetCachedEntityCount());
            ImGuiIV.TextUnformatted("Current Cached Players Count: {0}", SHDNContentCacheManager.GetCachedPlayersCount());
            ImGuiIV.TextUnformatted("(LEGACY) metadata Count: {0}", GTA.ContentCache.metadata.Count);

            DrawCachedEntitiesNode();
            DrawCachedPlayersNode();
            ImGuiIV.TreePop();
        }

        private static void DrawCachedEntitiesNode()
        {
            if (!ImGuiIV.TreeNode("Cached entities"))
                return;

            ImGuiIV.CheckBox("ShowCachedEntitiesWithOwnerOnly", ref showCachedEntitiesWithOwnerOnly);
            ImGuiIV.SliderInt("ShowCachedEntitiesOfThisTypeOnly", ref shownCachedEntityType, 0, 9);

            ImGuiIV.TextDisabled("Show entities of type: {0}", shownCachedEntityType == 0 ? "ALL" : ((GTA.HandleType)shownCachedEntityType).ToString());

            CachedEntity[] cachedEntities = SHDNContentCacheManager.GetCachedEntities();
            for (int i = 0; i < cachedEntities.Length; i++)
            {
                CachedEntity cachedEntity = cachedEntities[i];

                // Filter
                if (showCachedEntitiesWithOwnerOnly && cachedEntity.OwnerScriptID == Guid.Empty)
                    continue;
                if (shownCachedEntityType != 0)
                {
                    if ((int)cachedEntity.TheEntity.Type != shownCachedEntityType)
                        continue;
                }

                if (ImGuiIV.TreeNode(string.Format("Cached Entity {0} (Type: {1})", cachedEntity.TheEntity.UID, cachedEntity.TheEntity.Type)))
                {
                    ImGuiIV.TextUnformatted("OwnerScriptID: {0}", cachedEntity.OwnerScriptID);
                    ImGuiIV.TextUnformatted("Entity Type: {0}", cachedEntity.TheEntity.Type);
                    ImGuiIV.TextUnformatted("Entity Handle: {0}", cachedEntity.TheEntity.UID);

                    ImGuiIV.TreePop();
                }
            }

            ImGuiIV.TreePop();
        }
        private static void DrawCachedPlayersNode()
        {
            if (!ImGuiIV.TreeNode("Cached players"))
                return;

            GTA.Player[] cachedPlayers = SHDNContentCacheManager.GetCachedPlayers();

            if (cachedPlayers != null)
            {
                for (int i = 0; i < cachedPlayers.Length; i++)
                {
                    GTA.Player cachedPlayer = cachedPlayers[i];

                    if (ImGuiIV.TreeNode(string.Format("Cached Player {0} (IsLocalPlayer: {1})", i, cachedPlayer.isLocalPlayer)))
                    {
                        ImGuiIV.TextUnformatted("ID: {0}", cachedPlayer.ID);
                        ImGuiIV.TextUnformatted("Index: {0}", cachedPlayer.Index);
                        ImGuiIV.TextUnformatted("PedHandle: {0}", cachedPlayer.PedHandle);
                        ImGuiIV.TextUnformatted("Name: {0}", cachedPlayer.Name);
                        ImGuiIV.TextUnformatted("isActive: {0}", cachedPlayer.isActive);
                        ImGuiIV.TextUnformatted("isLocalPlayer: {0}", cachedPlayer.isLocalPlayer);

                        ImGuiIV.TreePop();
                    }
                }
            }

            ImGuiIV.TreePop();
        }

        private static void DrawGameNode()
        {
            if (!ImGuiIV.TreeNode("Game"))
                return;

            ImGuiIV.SeparatorText("States");
            ImGuiIV.BeginDisabled();
            // Read-only display (the checkboxes are disabled), so copies are enough
            bool firstFrame = Main.Instance.FirstFrame;
            bool isWindowInFocus = Main.Instance.IsGTAIVWindowInFocus;
            bool lastReportedFocus = Main.Instance.LastReportedFocus;
            ImGuiIV.CheckBox("FirstFrame", ref firstFrame);
            ImGuiIV.CheckBox("IsGTAIVWindowInFocus", ref isWindowInFocus);
            ImGuiIV.CheckBox("LastReportedFocus", ref lastReportedFocus);
            ImGuiIV.EndDisabled();

            ImGuiIV.Spacing();

            DrawPadNode();
            DrawPlayerNode();
            DrawPlayersNode();
            DrawPhoneNode();
            DrawZonesNode();
            ImGuiIV.TreePop();
        }

        private static void DrawPadNode()
        {
            if (!ImGuiIV.TreeNode("Pad"))
                return;

            IVPad pad = IVPad.GetPad();
            UIntPtr padPtr = pad == null ? UIntPtr.Zero : pad.GetUIntPtr();

            if (padPtr == UIntPtr.Zero)
            {
                ImGuiIV.TextDisabled("Pad does not exist yet");
            }
            else
            {
                ImGuiIV.TextUnformatted("Pad Pointer: {0} ({1})", padPtr, padPtr.ToUInt32().ToString("X"));

                unsafe
                {
                    bool isUsingController = *(bool*)(padPtr.ToUInt32() + 0x328C);
                    ImGuiIV.TextUnformatted("isUsingController: {0}", isUsingController);
                }
            }

            ImGuiIV.TreePop();
        }
        private static void DrawPlayerNode()
        {
            if (!ImGuiIV.TreeNode("Player"))
                return;

            UIntPtr playerPedPtr = IVPlayerInfo.FindThePlayerPed();

            if (playerPedPtr != UIntPtr.Zero)
            {
                ImGuiIV.TextUnformatted("Player Ped Pointer: {0} ({1})", playerPedPtr, playerPedPtr.ToUInt32().ToString("X"));
                ImGuiIV.TextUnformatted("PlayerHandle: {0}", Main.Instance.PlayerPedHandle);
                ImGuiIV.TextUnformatted("PlayerVehicleHandle: {0}", Main.Instance.PlayerVehicleHandle);
                ImGuiIV.TextUnformatted("DoesPlayerCharExists: {0}", IVSDKDotNet.Native.Natives.DOES_CHAR_EXIST(Main.Instance.PlayerPedHandle));
            }
            else
            {
                ImGuiIV.TextDisabled("Player does not exist yet");
            }

            ImGuiIV.TreePop();
        }
        private static void DrawPlayersNode()
        {
            if (!ImGuiIV.TreeNode("Players"))
                return;

            for (int i = 0; i < 32; i++)
            {
                ImGuiIV.TextUnformatted("Is player {0} active: {1}", i, IVPlayerInfo.IsPlayerActive(i));
            }

            ImGuiIV.TreePop();
        }
        private static void DrawPhoneNode()
        {
            if (!ImGuiIV.TreeNode("Phone"))
                return;

            IVPhoneInfo thePhoneInfo = IVPhoneInfo.ThePhoneInfo;

            if (thePhoneInfo != null && IVPlayerInfo.FindThePlayerPed() != UIntPtr.Zero)
            {
                ImGuiIV.TextUnformatted("Current Phone Number: {0}", thePhoneInfo.CurrentNumberInput);
                ImGuiIV.TextUnformatted("Phone State: {0}", (ePhoneState)thePhoneInfo.State);
            }
            else
            {
                ImGuiIV.TextDisabled("Phone is not initialized yet");
            }

            ImGuiIV.TreePop();
        }
        private static void DrawZonesNode()
        {
            if (!ImGuiIV.TreeNode("Zones"))
                return;

            ImGuiIV.TextDisabled("TotalNumberOfMapZones: {0}", IVTheZones.TotalNumberOfMapZones);
            ImGuiIV.TextDisabled("ZonesRevealed: {0}", IVTheZones.ZonesRevealed);

            if (ImGuiIV.Button("Reset"))
                IVTheZones.Reset();

            if (ImGuiIV.CollapsingHeader("Add new zone##ManagerZonesHeader"))
            {
                if (ImGuiIV.Button("Add"))
                    Logger.LogDebugEx("Added new zone. Index: {0}", IVTheZones.Add(zoneInfoLabel, zoneTextLabel, zoneMin, zoneMax));

                ImGuiIV.InputText("InfoLabel", ref zoneInfoLabel);
                ImGuiIV.InputText("TextLabel", ref zoneTextLabel);
                ImGuiIV.DragFloat3("Min", ref zoneMin);
                ImGuiIV.DragFloat3("Max", ref zoneMax);
            }

            IVZone[] zones = IVTheZones.MapZoneArray;
            for (int i = 0; i < zones.Length; i++)
            {
                IVZone zone = zones[i];

                if (ImGuiIV.TreeNode(string.Format("Zone #{0} ({1})", i, zone.InfoLabel)))
                {
                    ImGuiIV.TextUnformatted("InfoLabel: {0}", zone.InfoLabel);
                    ImGuiIV.TextUnformatted("TextLabel: {0}", zone.TextLabel);
                    ImGuiIV.TextUnformatted("MinX: {0}", zone.MinX);
                    ImGuiIV.TextUnformatted("MinY: {0}", zone.MinY);
                    ImGuiIV.TextUnformatted("MinZ: {0}", zone.MinZ);
                    ImGuiIV.TextUnformatted("MaxX: {0}", zone.MaxX);
                    ImGuiIV.TextUnformatted("MaxY: {0}", zone.MaxY);
                    ImGuiIV.TextUnformatted("MaxZ: {0}", zone.MaxZ);
                    ImGuiIV.TextUnformatted("Unk1: {0}", zone.Unk1);
                    ImGuiIV.TextUnformatted("Unk2: {0}", zone.Unk2);
                    ImGuiIV.TextUnformatted("PopulationType: {0}", zone.PopulationType);
                    ImGuiIV.TextUnformatted("Scumminess: {0}", zone.Scumminess);

                    ImGuiIV.TreePop();
                }
            }

            ImGuiIV.TreePop();
        }

        private static void DrawImGuiNode(IntPtr devicePtr)
        {
            if (!ImGuiIV.TreeNode("ImGui"))
                return;

            IntPtr rageD3D9DevicePtr = RAGE.GetDirect3DDevice9();
            ImGuiIV.TextUnformatted("RAGE Direct3D Device 9:        {0} ({1})", rageD3D9DevicePtr, rageD3D9DevicePtr.ToInt32().ToString("X"));
            ImGuiIV.TextUnformatted("EndScene Direct3D Device 9:    {0} ({1})", devicePtr, devicePtr.ToInt32().ToString("X"));

            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("ImGuiIV States");
            ImGuiIV.TextUnformatted("ActiveScriptWindows: {0}", ImGuiIV.ActiveScriptWindows);

            ImGuiIV.Spacing();
            ImGuiIV.SeparatorText("IO States");
            ImGuiIV_IO io = ImGuiIV.GetIO();
            ImGuiIV.TextUnformatted("WantCaptureKeyboard: {0}", io.WantCaptureKeyboard);
            ImGuiIV.TextUnformatted("WantCaptureMouse: {0}", io.WantCaptureMouse);
            ImGuiIV.TextUnformatted("WantTextInput: {0}", io.WantTextInput);

            ImGuiIV.TreePop();
        }

        private static void DrawFileCacheNode()
        {
            if (!ImGuiIV.TreeNode("File Cache Manager"))
                return;

            ImGuiIV.TextUnformatted("View all the currently cached files in the following directories");

            DrawCachedFilesHeader("Main Folder", Folder.Main);
            DrawCachedFilesHeader("Scripts Folder", Folder.Scripts);
            DrawCachedFilesHeader("Plugins Folder", Folder.Plugins);
            DrawCachedFilesHeader("Update Folder", Folder.Update);
            DrawCachedFilesHeader("IVSDKDotNet\\Bin Folder", Folder.IVSDKDotNet_Bin);
            DrawCachedFilesHeader("IVSDKDotNet\\Scripts Folder", Folder.IVSDKDotNet_Scripts);

            ImGuiIV.TreePop();
        }
        private static void DrawCachedFilesHeader(string label, Folder folder)
        {
            if (!ImGuiIV.CollapsingHeader(label))
                return;

            string[] files = FileCacheManager.GetCachedFiles(folder);

            ImGuiIV.TextColored(Color.Yellow, "{0} cached files.", files.Length);

            for (int i = 0; i < files.Length; i++)
                ImGuiIV.TextUnformatted(ImText.ForUnformatted(files[i]));
        }
        private static void DrawMinHookNode()
        {
            if (!ImGuiIV.TreeNode("MinHook Manager"))
                return;

            ImGuiIV.TextUnformatted("Registered Hooks count: {0}", MinHookManager.GetRegisteredHooksCount());
            ImGuiIV.TreePop();
        }

    }
}
#endif
