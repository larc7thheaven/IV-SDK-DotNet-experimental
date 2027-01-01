using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Classes;
using Manager.Classes.ScriptHookDotNet;
using Manager.Classes.Scripts;
using Manager.Classes.Threading;
using Manager.Managers;
using Manager.Classes.Plugins;

// Designed with ImRAD
// Check out the project on GitHub: https://github.com/tpecholt/imrad

namespace Manager.UI
{
    internal static class ManagerUI
    {

        #region Variables
        public static bool IsConfigUIOpened;

        // Filter
        private static bool showIVSDKDotNetScripts = true;
        private static bool showScriptHookDotNetScripts = true;
        private static bool showOnlyConstructedScripts = true;
        private static string scriptNameFilter;

        // Other
        private static IntPtr ivsdkDotNetLogo;
        #endregion

        #region Methods
        /// <summary>"Last {kind} Load Occured: N Second(s)/Minute(s)/Hour(s) ago (time)".</summary>
        private static string FormatLastLoad(string kind, DateTime loadTime)
        {
            TimeSpan ago = DateTime.Now - loadTime;

            if (ago.TotalSeconds < 59d)
                return string.Format("Last {0} Load Occured: {1} Second(s) ago ({2})", kind, (int)ago.TotalSeconds, loadTime);
            if (ago.TotalMinutes < 61d)
                return string.Format("Last {0} Load Occured: {1} Minute(s) ago ({2})", kind, (int)ago.TotalMinutes, loadTime);
            return string.Format("Last {0} Load Occured: {1} Hour(s) ago ({2})", kind, (int)ago.TotalHours, loadTime);
        }
        #endregion

        public static void DoUI(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            // Show public fields of scripts in another window
            ShowPublicFieldsWindow();

            if (!IsConfigUIOpened)
                return;

            // Create IV-SDK .NET logo texture
            if (ivsdkDotNetLogo == IntPtr.Zero)
                ivsdkDotNetLogo = Reflection.LocalImGuiIV.CreateTextureFromMemory(Properties.Resources.ivsdkdotnet_logo_small);

            /// @style Dark
            /// @unit px
            /// @begin TopWindow
            ImGuiIV.SetNextWindowSize(new Vector2(800f, 800f), eImGuiCond.FirstUseEver);
            if (ImGuiIV.Begin("IV-SDK .NET Manager###ManagerDesign", ref IsConfigUIOpened))
            {
                /// @separator

                /// @begin TabBar
                if (ImGuiIV.BeginTabBar("tabBar1"))
                {
                    /// @separator

#if DEBUG
                    DebugTab(devicePtr);
#endif
                    ScriptsTab();
                    PluginsTab(devicePtr, ctx);
                    SettingsTab();
                    AboutTab();

                    /// @separator
                    ImGuiIV.EndTabBar();
                }
                /// @end TabBar

                /// @separator
            }
            ImGuiIV.End();
            /// @end TopWindow
        }
        private static void ShowPublicFieldsWindow()
        {
            FoundScript[] activeScripts = ScriptManager.GetActiveScriptsSnapshot(); // snapshot: safe if scripts are removed meanwhile
            for (int i = 0; i < activeScripts.Length; i++)
            {
                FoundScript fs = activeScripts[i];

                // Aborts run on other threads and null EntryPoint, so read it once
                Type entryPoint = fs.EntryPoint;
                if (fs.PublicFieldsWindowOpen && entryPoint != null && !fs.WasAbortStarted())
                {
                    if (ImGuiIV.Begin(string.Format("Public fields of script {0}", entryPoint.FullName), ref fs.PublicFieldsWindowOpen))
                    {
                        ImGuiIV.SetWindowSize(new Vector2(550f, 600f), eImGuiCond.FirstUseEver);

                        // Public fields of entry point
                        if (ImGuiIV.CollapsingHeader(string.Format("{0}##{1}", entryPoint.Name, fs.ID)))
                        {
                            if (fs.EntryPointPublicFields != null && fs.EntryPointPublicFields.Length != 0)
                            {
                                for (int p = 0; p < fs.EntryPointPublicFields.Length; p++)
                                    ScriptFieldEditor.Draw(fs, fs.EntryPointPublicFields[p]);
                            }
                            else
                            {
                                ImGuiIV.TextDisabled("There are no public fields within this type.");
                            }
                        }

                        // Other public fields
                        if (fs.OtherPublicFields != null)
                        {
                            for (int p = 0; p < fs.OtherPublicFields.Count; p++)
                            {
                                if (ImGuiIV.CollapsingHeader(string.Format("{0}##{1}", fs.OtherPublicFields[p][0].DeclaringType.Name, fs.ID)))
                                {
                                    for (int pp = 0; pp < fs.OtherPublicFields[p].Length; pp++)
                                    {
                                        ScriptFieldEditor.Draw(fs, fs.OtherPublicFields[p][pp]);
                                    }
                                }
                            }
                        }

                    }
                    ImGuiIV.End();
                }
            }
        }

#if DEBUG
        private static string shdnMessageContent;
        private static int shdnMessageTimeMS;
        private static bool shdn_cc_showCachedEntitiesWithOwnerOnly;
        private static int shdn_cc_showCachedEntitiesOfThisTypeOnly;
        private static string zoneInfoLabel, zoneTextLabel;
        private static Vector3 zoneMin, zoneMax;
        private static void DebugTab(IntPtr devicePtr)
        {
            /// @begin TabItem
            if (ImGuiIV.BeginTabItem("DEBUG"))
            {
                /// @separator

                DebugThreadsNode();
                DebugIVSDKDotNetNode();
                DebugSHDNNode();
                DebugGameNode();
                DebugImGuiNode(devicePtr);
                DebugFileCacheNode();
                DebugMinHookNode();

                /// @separator
                ImGuiIV.EndTabItem();
            }
            /// @end TabItem
        }
        private static void DebugThreadsNode()
        {
            if (!ImGuiIV.TreeNode("Threads"))
                return;

            ImGuiIV.SeparatorText("Game Thread IDs");

            foreach(KeyValuePair<GameThread, ThreadData> pairs in ThreadManager.GetDataOfGameThreads())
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
                    ImGuiIV.TextUnformatted("Type: {0}", thread.Type);

                    ImGuiIV.Spacing();
                    ImGuiIV.TextDisabled("States");
                    ImGuiIV.TextUnformatted("ThreadState: {0}", thread.ThreadState);
                    ImGuiIV.TextUnformatted("IsRunning: {0}", thread.IsRunning);
                    ImGuiIV.TextUnformatted("IsInLoop: {0}", thread.IsInLoop);
                    ImGuiIV.TextUnformatted("IsThreadAbleToTick: {0}", thread.IsThreadAbleToTick);
                    ImGuiIV.TextUnformatted("WasShutdownRequested: {0}", thread.WasShutdownRequested);
                    ImGuiIV.TreePop();
                }
            }

            ImGuiIV.Spacing(3);
            ImGuiIV.TreePop();
        }

        private static void DebugIVSDKDotNetNode()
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

        private static void DebugSHDNNode()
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

            if (ImGuiIV.TreeNode("Cached entities"))
            {
                ImGuiIV.CheckBox("ShowCachedEntitiesWithOwnerOnly", ref shdn_cc_showCachedEntitiesWithOwnerOnly);
                ImGuiIV.SliderInt("ShowCachedEntitiesOfThisTypeOnly", ref shdn_cc_showCachedEntitiesOfThisTypeOnly, 0, 9);

                ImGuiIV.TextDisabled("Show entities of type: {0}", shdn_cc_showCachedEntitiesOfThisTypeOnly == 0 ? "ALL" : ((GTA.HandleType)shdn_cc_showCachedEntitiesOfThisTypeOnly).ToString());

                CachedEntity[] cachedEntities = SHDNContentCacheManager.GetCachedEntities();
                for (int i = 0; i < cachedEntities.Length; i++)
                {
                    CachedEntity cachedEntity = cachedEntities[i];

                    // Filter
                    if (shdn_cc_showCachedEntitiesWithOwnerOnly && cachedEntity.OwnerScriptID == Guid.Empty)
                        continue;
                    if (shdn_cc_showCachedEntitiesOfThisTypeOnly != 0)
                    {
                        if ((int)cachedEntity.TheEntity.Type != shdn_cc_showCachedEntitiesOfThisTypeOnly)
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

            if (ImGuiIV.TreeNode("Cached players"))
            {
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

            ImGuiIV.TreePop();
        }

        private static void DebugGameNode()
        {
            if (!ImGuiIV.TreeNode("Game"))
                return;

            ImGuiIV.SeparatorText("States");
            ImGuiIV.BeginDisabled();
            // Read-only display (the checkboxes are disabled), so copies are enough
            bool firstFrame = Main.Instance.FirstFrame;
            bool isWindowInFocus = Main.Instance.IsGTAIVWindowInFocus;
            bool focusChangedEventCalled = Main.Instance.OnWindowFocusChangedEventCalled;
            ImGuiIV.CheckBox("FirstFrame", ref firstFrame);
            ImGuiIV.CheckBox("IsGTAIVWindowInFocus", ref isWindowInFocus);
            ImGuiIV.CheckBox("OnWindowFocusChangedEventCalled", ref focusChangedEventCalled);
            ImGuiIV.EndDisabled();

            ImGuiIV.Spacing();

            // Pad
            if (ImGuiIV.TreeNode("Pad"))
            {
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

            // Player
            if (ImGuiIV.TreeNode("Player"))
            {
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

            // Players
            if (ImGuiIV.TreeNode("Players"))
            {
                for (int i = 0; i < 32; i++)
                {
                    ImGuiIV.TextUnformatted("Is player {0} active: {1}", i, IVPlayerInfo.IsPlayerActive(i));
                }

                ImGuiIV.TreePop();
            }

            // Phone
            if (ImGuiIV.TreeNode("Phone"))
            {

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

            // Zones
            if (ImGuiIV.TreeNode("Zones"))
            {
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


            ImGuiIV.TreePop();
        }

        private static void DebugImGuiNode(IntPtr devicePtr)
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

        private static void DebugFileCacheNode()
        {
            if (!ImGuiIV.TreeNode("File Cache Manager"))
                return;

            ImGuiIV.TextUnformatted("View all the currently cached files in the following directories");

            DebugCachedFilesHeader("Main Folder", Folder.Main);
            DebugCachedFilesHeader("Scripts Folder", Folder.Scripts);
            DebugCachedFilesHeader("Plugins Folder", Folder.Plugins);
            DebugCachedFilesHeader("Update Folder", Folder.Update);
            DebugCachedFilesHeader("IVSDKDotNet\\Scripts Folder", Folder.IVSDKDotNet_Scripts);

            ImGuiIV.TreePop();
        }
        private static void DebugCachedFilesHeader(string label, Folder folder)
        {
            if (!ImGuiIV.CollapsingHeader(label))
                return;

            string[] files = FileCacheManager.GetCachedFiles(folder);

            ImGuiIV.TextColored(Color.Yellow, "{0} cached files.", files.Length);

            for (int i = 0; i < files.Length; i++)
                ImGuiIV.TextUnformatted(ImText.ForUnformatted(files[i]));
        }
        private static void DebugMinHookNode()
        {
            if (!ImGuiIV.TreeNode("MinHook Manager"))
                return;

            ImGuiIV.TextUnformatted("Registered Hooks count: {0}", MinHookManager.GetRegisteredHooksCount());
            ImGuiIV.TreePop();
        }
#endif


        private static bool PassesScriptFilter(FoundScript fs)
        {
            // Being aborted (on another thread): about to leave the list, and its EntryPoint goes away
            if (fs.WasAbortStarted())
                return false;

            if (showOnlyConstructedScripts && !fs.WasConstructed())
                return false;

            if (fs.IsIVSDKDotNetScript ? !showIVSDKDotNetScripts : !showScriptHookDotNetScripts)
                return false;

            if (string.IsNullOrWhiteSpace(scriptNameFilter))
                return true;

            string entryPointName = fs.GetEntryPointName();
            return (entryPointName != null && entryPointName.IndexOf(scriptNameFilter, StringComparison.OrdinalIgnoreCase) != -1)
                || fs.TheFileInfo.DoesStringMatchWithAnyFileName(scriptNameFilter, true, true);
        }

        /// <summary>Draws the collapsing header of one script and, when open, its controls and details.</summary>
        private static void DrawScriptEntry(FoundScript fs)
        {
            bool constructed = fs.WasConstructed();

            // Make it obvious when a script was not yet constructed
            if (!constructed)
            {
                ImGuiIV.PushStyleColor(eImGuiCol.Header,        Color.FromArgb(100, 255, 255, 0));
                ImGuiIV.PushStyleColor(eImGuiCol.HeaderHovered, Color.FromArgb(150, 255, 255, 0));
                ImGuiIV.PushStyleColor(eImGuiCol.HeaderActive,  Color.FromArgb(165, 255, 255, 0));
            }

            bool open = ImGuiIV.CollapsingHeader(string.Format("{0} ({1} - {2})", fs.GetEntryPointName(), fs.ScriptType, fs.ID));

            if (!constructed)
                ImGuiIV.PopStyleColor(3);

            if (!open)
                return;

            if (!constructed)
            {
                ImGuiIV.TextColored(Color.Yellow, "This script was not constructed yet.");
                ImGuiIV.TextColored(Color.Yellow, "More things will be available here once the script was constructed.");
                ImGuiIV.Spacing();
            }

            DrawScriptControls(fs, constructed);

            ImGuiIV.Spacing(4);
            ImGuiIV.SeparatorText("Details");
            DrawScriptDetailsTable(fs);

            if (constructed)
            {
                ImGuiIV.Spacing(3);
                ImGuiIV.CheckBox("Show public field(s)", ref fs.PublicFieldsWindowOpen);

                ImGuiIV.Spacing(4);
                ImGuiIV.SeparatorText("Registered Stuff");

                DrawRegisteredList("console command(s)", "console commands", fs.ConsoleCommands?.Count, fs.ID, () =>
                {
                    foreach (string key in fs.ConsoleCommands.Keys.ToArray())
                        ImGuiIV.BulletText(ImText.ForFormatted(key));
                });
                DrawRegisteredList("phone number(s)", "phone numbers", fs.BoundPhoneNumbers?.Count, fs.ID, () =>
                {
                    foreach (string key in fs.BoundPhoneNumbers.Keys.ToArray())
                        ImGuiIV.BulletText(ImText.ForFormatted(key));
                });
                DrawRegisteredList("texture(s)", "textures", fs.Textures?.Count, fs.ID, () => DrawTextureGrid(fs.GetTexturesSnapshot()));
            }

            ImGuiIV.Spacing(3);
        }

        private static void DrawScriptControls(FoundScript fs, bool constructed)
        {
            ImGuiIV.SeparatorText("Control");

            if (ImGuiIV.Button("Abort this script", new Vector2(150f, 0f)))
            {
                ThreadManager.QueueScriptControl(() =>
                {
                    if (!fs.RemovedFromManager) // clicked twice, or it stopped meanwhile
                        ScriptManager.AbortScript(AbortReason.Manual, fs, false, true);
                });
            }

            ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
            if (ImGuiIV.Button("Reload this script", new Vector2(170f, 0f)))
            {
                ThreadManager.QueueScriptControl(() =>
                {
                    if (fs.RemovedFromManager) // clicked twice, or it stopped meanwhile
                        return;

                    string fullPath = fs.TheFileInfo.FullPath;
                    string actualName = fs.GetEntryPointName() ?? fs.TheFileInfo.FileName;

                    if (!ScriptManager.AbortScript(AbortReason.Manual, fs, true))
                        Logger.LogWarningEx("Failed to abort script '{0}'!", actualName);
                    else if (!ScriptManager.LoadAssembly(fullPath))
                        Logger.LogWarningEx("Failed to reload script '{0}'!", actualName);
                });
            }

            if (constructed)
            {
                ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                if (ImGuiIV.Button(fs.Running ? "Pause this script" : "Resume this script", new Vector2(170f, 0f)))
                    fs.Running = !fs.Running;
            }
        }

        private static void DrawScriptDetailsTable(FoundScript fs)
        {
            if (!ImGuiIV.BeginTable("table2", 2, eImGuiTableFlags.BordersInnerH | eImGuiTableFlags.BordersInnerV | eImGuiTableFlags.BordersOuterH | eImGuiTableFlags.BordersOuterV))
                return;

            bool showNoAbortForced = fs.IsIVSDKDotNetScript && fs.IsReady();

            ImGuiIV.TableSetupColumn("Property", eImGuiTableColumnFlags.WidthFixed, 150);
            ImGuiIV.TableSetupColumn("Value");
            ImGuiIV.TableHeadersRow();
            ImGuiIV.TableNextRow(0, 0);
            ImGuiIV.TableSetColumnIndex(0);

            // Property names
            ImGuiIV.TextUnformatted("Type");
            ImGuiIV.TextUnformatted("ID");
            ImGuiIV.TextUnformatted("Actual Name");
            ImGuiIV.TextUnformatted("File Name");
            ImGuiIV.TextUnformatted("Path");
            ImGuiIV.TextUnformatted("Active Tasks");
            ImGuiIV.TextUnformatted("Uses Threaded Tick");
            if (showNoAbortForced)
                ImGuiIV.TextUnformatted("No Abort Forced");
            ImGuiIV.TextUnformatted("Was Constructed");
            ImGuiIV.TextUnformatted("Is Ready");
            ImGuiIV.TextUnformatted("Is Running");

            // Values, in the same order
            ImGuiIV.TableNextColumn(1);

            ImGuiIV.TextUnformatted(fs.ScriptType.ToString());
            ImGuiIV.TextUnformatted(fs.ID.ToString());
            ImGuiIV.TextUnformatted(ImText.ForUnformatted(fs.GetEntryPointName() ?? "-"));
            ImGuiIV.TextUnformatted(ImText.ForUnformatted(fs.TheFileInfo.FileName));
            ImGuiIV.TextUnformatted(ImText.ForUnformatted(fs.TheFileInfo.FullPath));
            ImGuiIV.SetItemTooltip(ImText.ForFormatted(fs.TheFileInfo.FullPath));
            ImGuiIV.TextUnformatted(TaskManager.GetActiveTasksCountOf(fs.ID).ToString());
            ImGuiIV.TextUnformatted((fs.ThreadID != -1).ToString());
            if (showNoAbortForced)
                ImGuiIV.TextUnformatted((fs.GetTheScriptObject() is Script script && script.ForceNoAbort).ToString());
            ImGuiIV.TextUnformatted(fs.WasConstructed().ToString());
            ImGuiIV.TextUnformatted(fs.IsReady().ToString());
            ImGuiIV.TextUnformatted(fs.Running.ToString());

            ImGuiIV.EndTable();
        }

        /// <summary>
        /// Draws a "N registered X" collapsing header that is disabled when empty. <paramref name="count"/> is read once, so a script
        /// thread registering something meanwhile cannot unbalance BeginDisabled/EndDisabled.
        /// </summary>
        /// <param name="count">Item count, or null when the script's list is not initialized.</param>
        private static void DrawRegisteredList(string itemsLabel, string listName, int? count, Guid scriptId, Action drawItems)
        {
            if (!count.HasValue)
            {
                ImGuiIV.TextUnformatted(string.Format("List of {0} is not initialized.", listName));
                return;
            }

            bool empty = count.Value == 0;
            if (empty)
                ImGuiIV.BeginDisabled();

            if (ImGuiIV.CollapsingHeader(string.Format("{0} registered {1}##{2}", count.Value, itemsLabel, scriptId)) && !empty)
                drawItems();

            if (empty)
                ImGuiIV.EndDisabled();
        }

        /// <summary>Draws the textures as 64px thumbnails that wrap to the next line at the window edge.</summary>
        private static void DrawTextureGrid(IntPtr[] textures)
        {
            Vector2 buttonSize = new Vector2(64f);
            float windowVisibleX2 = ImGuiIV.GetWindowPos().X + ImGuiIV.GetWindowContentRegionMax().X;

            for (int c = 0; c < textures.Length; c++)
            {
                IntPtr txtPtr = textures[c];

                ImGuiIV.PushID(c);

                Vector2 pos = ImGuiIV.GetCursorScreenPos();
                ImGuiIV.Image(txtPtr, buttonSize);
                ImGuiIV.ImagePreviewToolTip(txtPtr, buttonSize, pos, 32f, 5f);

                // Stay on this line if the next thumbnail still fits
                float nextButtonX2 = ImGuiIV.GetItemRectMax().X + 10f + buttonSize.X;
                if (c + 1 < textures.Length && nextButtonX2 < windowVisibleX2)
                    ImGuiIV.SameLine();

                ImGuiIV.PopID();
            }
        }

        private static void ScriptsTab()
        {
            /// @begin TabItem
            if (ImGuiIV.BeginTabItem("Scripts"))
            {
                /// @separator

                /// @begin Separator
                ImGuiIV.SeparatorText("Details");
                /// @end Separator

                /// @begin Text
                ImGuiIV.TextUnformatted(string.Format("Active IV-SDK .NET Scripts: {0}", ScriptManager.GetIVSDKDotNetScripts().Length));
                /// @end Text

                /// @begin Text
                ImGuiIV.TextUnformatted(string.Format("Active ScriptHookDotNet Scripts: {0}", ScriptManager.GetScriptHookDotNetScripts().Length));
                /// @end Text

                /// @begin Text
                ImGuiIV.TextUnformatted(FormatLastLoad("Script", ScriptManager.LastScriptLoadTime));
                /// @end Text

                /// @begin Separator
                ImGuiIV.Spacing(3);
                ImGuiIV.SeparatorText("Control");
                /// @end Separator

                /// @begin Button
                if (ImGuiIV.Button("Abort all Scripts", new Vector2(150f, 0f)))
                {
                    ThreadManager.QueueScriptControl(() => ScriptManager.AbortScripts(null, AbortReason.Manager));
                }
                /// @end Button

                /// @begin Separator
                ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
                ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Vertical);
                /// @end Separator

                /// @begin Button
                ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
                if (ImGuiIV.Button("Abort all IV-SDK .NET Scripts", new Vector2(250f, 0f)))
                {
                    ThreadManager.QueueScriptControl(() => ScriptManager.AbortScripts(ScriptType.IVSDKDotNet, AbortReason.Manager));
                }
                /// @end Button

                /// @begin Button
                ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                if (ImGuiIV.Button("Abort all ScriptHookDotNet Scripts", new Vector2(290f, 0f)))
                {
                    ThreadManager.QueueScriptControl(() => ScriptManager.AbortScripts(ScriptType.ScriptHookDotNet, AbortReason.Manager));
                }
                /// @end Button

                /// @begin Separator
                ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Horizontal);
                /// @end Separator

                /// @begin Button
                if (ImGuiIV.Button("Reload all Scripts", new Vector2(150f, 0f)))
                {
                    ThreadManager.QueueScriptControl(ScriptManager.LoadAllScripts);
                }
                /// @end Button

                /// @begin Separator
                ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
                ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Vertical);
                /// @end Separator

                /// @begin Button
                ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
                if (ImGuiIV.Button("Reload all IV-SDK .NET Scripts", new Vector2(250f, 0f)))
                {
                    ThreadManager.QueueScriptControl(ScriptManager.LoadIVSDKDotNetScripts);
                }
                /// @end Button

                /// @begin Button
                ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                if (ImGuiIV.Button("Reload all ScriptHookDotNet Scripts", new Vector2(290f, 0f)))
                {
                    ThreadManager.QueueScriptControl(ScriptManager.LoadSHDNScripts);
                }
                /// @end Button

                /// @begin Separator
                ImGuiIV.Spacing(3);
                ImGuiIV.SeparatorText("Active Scripts");
                /// @end Separator

                /// @begin CheckBox
                ImGuiIV.CheckBox("Show IV-SDK .NET scripts", ref showIVSDKDotNetScripts);
                /// @end CheckBox

                /// @begin CheckBox
                ImGuiIV.SameLine(0, 2 * ImGuiIV.GetStyle().ItemSpacing.X);
                ImGuiIV.CheckBox("Show ScriptHookDotNet scripts", ref showScriptHookDotNetScripts);
                /// @end CheckBox

                /// @begin CheckBox
                ImGuiIV.SameLine(0, 2 * ImGuiIV.GetStyle().ItemSpacing.X);
                ImGuiIV.CheckBox("Show constructed scripts only", ref showOnlyConstructedScripts);
                /// @end CheckBox

                /// @begin Text
                ImGuiIV.TextUnformatted("Search for scripts by file name or actual name");
                /// @end Text

                /// @begin Input
                ImGuiIV.SetNextItemWidth(350);
                ImGuiIV.InputText("##scriptNameFilterInputText", ref scriptNameFilter);
                /// @end Input

                /// @begin Separator
                ImGuiIV.Spacing(3);
                ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Horizontal);
                /// @end Separator

                if (ScriptManager.GetActiveScriptsCount() == 0)
                {
                    /// @begin Text
                    ImGuiIV.TextDisabled("There are currently no active scripts.");
                    /// @end Text
                }
                else
                {
                    FoundScript[] activeScripts = ScriptManager.GetActiveScriptsSnapshot(); // snapshot: safe if scripts are removed meanwhile
                    for (int i = 0; i < activeScripts.Length; i++)
                    {
                        FoundScript fs = activeScripts[i];

                        if (!PassesScriptFilter(fs))
                            continue;

                        DrawScriptEntry(fs);
                    }
                }

                /// @separator
                ImGuiIV.EndTabItem();
            }
            /// @end TabItem
        }
        private static void PluginsTab(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            /// @begin TabItem
            if (ImGuiIV.BeginTabItem("Plugins"))
            {

                /// @begin Separator
                ImGuiIV.SeparatorText("Details");
                /// @end Separator

                /// @begin Text
                ImGuiIV.TextUnformatted(string.Format("Active Plugins: {0}", PluginManager.GetActivePluginsCount()));
                /// @end Text

                /// @begin Text
                ImGuiIV.TextUnformatted(FormatLastLoad("Plugin", PluginManager.LastPluginLoadTime));
                /// @end Text

                /// @begin Separator
                ImGuiIV.Spacing(3);
                ImGuiIV.SeparatorText("Control");
                /// @end Separator

                /// @begin Button
                if (ImGuiIV.Button("Reload all plugins", new Vector2(150f, 0f)))
                {
                    ThreadManager.QueueScriptControl(PluginManager.LoadPlugins);
                }
                /// @end Button

                ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);

                /// @begin Button
                if (ImGuiIV.Button("Unload all plugins", new Vector2(150f, 0f)))
                {
                    ThreadManager.QueueScriptControl(() => PluginManager.UnloadPlugins(AbortReason.Manual, true));
                }
                /// @end Button

                /// @begin Separator
                ImGuiIV.Spacing(3);
                ImGuiIV.SeparatorText("Active plugins");
                /// @end Separator

                if (PluginManager.GetActivePluginsCount() == 0)
                {
                    /// @begin Text
                    ImGuiIV.TextDisabled("There are currently no active plugins.");
                    /// @end Text
                }
                else
                {
                    /// @begin Text
                    ImGuiIV.TextDisabled("Tip: Right-click on a Plugin to open up a popup which gives you some control over the Plugin.");
                    /// @end Text

                    ImGuiIV.Spacing(2);

                    FoundPlugin[] pluginsToShow = PluginManager.GetActivePluginsSnapshot();
                    for (int i = 0; i < pluginsToShow.Length; i++)
                    {
                        FoundPlugin plugin = pluginsToShow[i];

                        // An unload (also from another thread) clears ThePluginInstance, so read it once
                        IVSDKDotNet.Manager.ManagerPlugin instance = plugin.ThePluginInstance;
                        if (!plugin.IsReady() || instance == null)
                            continue;

                        /// @begin CollapsingHeader
                        if (ImGuiIV.CollapsingHeader(string.Format("{0} by {1}##IVSDKDotNetManagerPlugin", instance.DisplayName, instance.Author)))
                        {
                            // Allow plugin to draw their own stuff within this CollapsingHeader
                            PluginManager.RaiseOnImGuiManagerRenderingEvent(plugin, devicePtr);
                        }
                        /// @end CollapsingHeader

                        // The plugin threw while drawing and got unloaded
                        if (!plugin.IsReady())
                            continue;

                        /// @begin Popup
                        // When CollapsingHeader was right-clicked, a popup will appear.
                        if (ImGuiIV.BeginPopupContextItem(string.Format("##PluginContextItem{0}", plugin.ID), eImGuiPopupFlags.MouseButtonRight))
                        {
                            if (ImGuiIV.Selectable("Unload this Plugin"))
                            {
                                if (plugin.CanBeAborted(AbortReason.Manual, false))
                                {
                                    PluginManager.UnloadPlugin(AbortReason.Manual, plugin, true);
                                }
                                else
                                {
                                    NotificationUI.ShowNotification(NotificationType.Info, DateTime.UtcNow.AddSeconds(5d), string.Format("Plugin {0} cannot be unloaded.", plugin.GetEntryPointName() ?? plugin.FileName), "The Plugin set to never allow unloads except if it creates an error.", "PLUGIN_CANNOT_BE_ABORTED");
                                }
                            }
                            if (ImGuiIV.Selectable("Reload this Plugin"))
                            {
                                if (plugin.CanBeAborted(AbortReason.Manual, false))
                                {
                                    string fullPath = plugin.FullPath;
                                    string actualName = plugin.GetEntryPointName() ?? plugin.FileName;
                                    if (PluginManager.UnloadPlugin(AbortReason.Manual, plugin, true))
                                    {
                                        if (!PluginManager.LoadAssembly(fullPath))
                                        {
                                            Logger.LogWarningEx("Failed to reload Plugin '{0}'!", actualName);
                                        }
                                    }
                                    else
                                    {
                                        Logger.LogWarningEx("Failed to unload Plugin '{0}'!", actualName);
                                    }
                                }
                                else
                                {
                                    NotificationUI.ShowNotification(NotificationType.Info, DateTime.UtcNow.AddSeconds(5d), string.Format("Plugin {0} cannot be reloaded.", plugin.GetEntryPointName() ?? plugin.FileName), "The Plugin set to never allow unloads except if it creates an error.", "PLUGIN_CANNOT_BE_ABORTED");
                                }
                            }
                            if (ImGuiIV.Selectable("Close popup"))
                            {
                                ImGuiIV.CloseCurrentPopup();
                            }
                            ImGuiIV.EndPopup();
                        }
                        /// @begin Popup
                    }
                }

                ImGuiIV.EndTabItem();
            }
            /// @end TabItem
        }
        private static void SettingsTab()
        {
            if (ImGuiIV.BeginTabItem("Settings"))
            {
                /// @begin Text
                ImGuiIV.TextUnformatted("Change some IV-SDK .NET settings.");
                /// @end Text

                /// @begin Button
                ImGuiIV.Spacing(3);
                if (ImGuiIV.Button("Save settings", new Vector2(210f, 0f)))
                    Config.SaveSettings();
                /// @end Button

                /// @begin Button
                ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                if (ImGuiIV.Button("Restore default settings", new Vector2(210f, 0f)))
                    ImGuiIV.OpenPopup("Restore default settings?");
                /// @end Button

                ImGuiIV.CreateSimplePopupDialog("Restore default settings?", string.Format("This will reset all settings to its default value and will save the file.{0}" +
                    "Are you sure you want to restore the default settings?", Environment.NewLine), true, true, true, "Yes", "No", () =>
                    {
                        Config.RestoreDefaults();
                        Config.SaveSettings();
                    }, () => ImGuiIV.CloseCurrentPopup());

                /// @begin CollapsingHeader
                if (ImGuiIV.CollapsingHeader("Main"))
                {
                    ImGuiIV.Spacing(2);

                    /// @begin CheckBox
                    ImGuiIV.HelpMarker(string.Format("Sets if the IVSDKDotNet.log file should be created in the main directory of GTA IV or not.{0}" +
                        "If set to false, the Log files will be created in the 'logs' folder within the 'IVSDKDotNet' directory.", Environment.NewLine));
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("CreateLogFilesInMainDirectory", ref Config.CreateLogFilesInMainDirectory);
                    /// @end CheckBox

                    /// @begin CheckBox
                    ImGuiIV.HelpMarker("Sets if the Manager can check for new IV-SDK .NET updates.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("EnableAutomaticUpdateCheck", ref Config.EnableAutomaticUpdateCheck);
                    /// @end CheckBox

                    ImGuiIV.Dummy(new Vector2(0f, 4f));
                }
                /// @end CollapsingHeader

                /// @begin CollapsingHeader
                if (ImGuiIV.CollapsingHeader("Keys"))
                {
                    WebPagePrompt.AskToOpenWebPageButton(true, "Click here to find a list of all key names (Links to docs.microsoft.com).", Vector2.Zero, new Uri("https://docs.microsoft.com/en-us/dotnet/api/system.windows.forms.keys?view=windowsdesktop-6.0"));
                    ImGuiIV.TextUnformatted("Recommended modifiers that can be used with all keys: Control, Alt, Shift.");
                    ImGuiIV.Spacing(2);

                    /// @begin Input
                    ImGuiIV.HelpMarker(string.Format("Defines the key that is used to switch the cursor visiblity which is used for script windows, the IV-SDK .NET console and manager window.{0}" +
                        "If the cursor is visible, the mouse input of GTA IV will be disabled.", Environment.NewLine));
                    ImGuiIV.SameLine();
                    ImGuiIV.SetNextItemWidth(200);
                    ImGuiIV.InputText("SwitchCursorKey", ref Config.SwitchCursorKey);
                    /// @end Input

                    /// @begin Input
                    ImGuiIV.HelpMarker("Defines the key that is used to open/close the IV-SDK .NET manager window.");
                    ImGuiIV.SameLine();
                    ImGuiIV.SetNextItemWidth(200);
                    ImGuiIV.InputText("OpenManagerWindowKey", ref Config.OpenManagerWindowKey);
                    /// @end Input

                    /// @begin Input
                    ImGuiIV.HelpMarker("Defines the key that is used to open/close the IV-SDK .NET console.");
                    ImGuiIV.SameLine();
                    ImGuiIV.SetNextItemWidth(200);
                    ImGuiIV.InputText("OpenConsoleKey", ref Config.OpenConsoleKey);
                    /// @end Input

                    /// @begin Input
                    ImGuiIV.HelpMarker("Defines the key that is used to reload all scripts.");
                    ImGuiIV.SameLine();
                    ImGuiIV.SetNextItemWidth(200);
                    ImGuiIV.InputText("ReloadScriptsKey", ref Config.ReloadScriptsKey);
                    /// @end Input
                }
                /// @end CollapsingHeader

                /// @begin CollapsingHeader
                if (ImGuiIV.CollapsingHeader("Scripts"))
                {
                    ImGuiIV.Spacing(2);

                    ImGuiIV.HelpMarker(string.Format("If set to true, this makes it so that scripts which have this property set, are not able to be aborted if all scripts are being aborted via the console or manager, making it act more like an ASI mod.{0}" +
                        "It is however still possible for them to be unloaded, by either the scripts creating an error and the manager catching them, or by the user to reload each script manually via the manager.", Environment.NewLine));
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowScriptsToForceNoAbort", ref Config.AllowScriptsToForceNoAbort);

                    ImGuiIV.HelpMarker("Sets if all running scripts will pause from executing when the GTA IV window is not currently in focus.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("PauseExecutionWhenNotInFocus", ref Config.PauseScriptExecutionWhenNotInFocus);

                    ImGuiIV.HelpMarker(string.Format("This prevents scripts from loading if the IVSDKDotNetWrapper version the script was made with is older then the current one.{0}" +
                        "Setting this to false will load every script even if the IVSDKDotNetWrapper version the script was made with is older then the current one.", Environment.NewLine));
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("DoNotLoadLegacyScripts", ref Config.DoNotLoadLegacyScripts);

                    ImGuiIV.HelpMarker("This reloads all scripts right before loading a save, starting a new game or when switching episodes.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("ReloadScriptsOnReload", ref Config.ReloadScriptsOnReload);

                    ImGuiIV.HelpMarker("This will load your ScriptHookDotNet mods within the 'scripts' folder located in the main directory of GTA IV.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("LoadScriptHookDotNetScripts", ref Config.LoadScriptHookDotNetScripts);

                    ImGuiIV.Dummy(new Vector2(0f, 4f));
                }
                /// @end CollapsingHeader

                /// @begin CollapsingHeader
                if (ImGuiIV.CollapsingHeader("Notification"))
                {
                    ImGuiIV.Spacing(2);

                    ImGuiIV.HelpMarker("If set to false, no notifications will be shown on screen. This is not recommended as you might miss important notifications.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("ShowNotifications", ref Config.ShowNotifications);

                    ImGuiIV.Dummy(new Vector2(0f, 4f));
                }
                /// @end CollapsingHeader

                /// @begin CollapsingHeader
                if (ImGuiIV.CollapsingHeader("Style"))
                {
                    ImGuiIV.Spacing(2);

                    ImGuiIV.HelpMarker("Sets the style of the ImGui windows.\nAvailable styles: dark, classic, light");
                    ImGuiIV.SameLine();
                    ImGuiIV.SetNextItemWidth(200);
                    ImGuiIV.InputText("ImGuiStyle", ref Config.ImGuiStyle);

                    ImGuiIV.HelpMarker("Sets if the IV-SDK .NET Manager and Console windows will use a custom theme instead of the one set above.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("UseCustomThemeForManagerAndConsole", ref Config.UseCustomThemeForManagerAndConsole);

                    ImGuiIV.HelpMarker("Adjusts the scale of all fonts in ImGui-based windows (e.g., Manager and Console).");
                    ImGuiIV.SameLine();
                    ImGuiIV.SetNextItemWidth(200);
                    ImGuiIV.DragFloat("GlobalFontScale", ref Config.GlobalFontScale, 0.01f, Config.MinimumFontScale, Config.MaximumFontScale);

                    ImGuiIV.Dummy(new Vector2(0f, 4f));
                }
                /// @end CollapsingHeader

                /// @begin CollapsingHeader
                if (ImGuiIV.CollapsingHeader("API"))
                {
                    ImGuiIV.Spacing(2);

                    ImGuiIV.HelpMarker(string.Format("Sets if API Connections are allowed.{0}" +
                        "If set to true, applications can connect to the IV-SDK .NET Manager via the API and see, for example, which scripts are running, or can even reload them.", Environment.NewLine));
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowConnections", ref Config.AllowRemoteConnections);

                    ImGuiIV.HelpMarker("Also accepts API connections from other machines. When off, only applications on this PC can connect.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowNonLocalConnections", ref Config.AllowNonLocalRemoteConnections);

                    ImGuiIV.HelpMarker("Shows a notification when some application connected with the IV-SDK .NET Manager via the API.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("ShowNotificationOnConnection", ref Config.ShowNotificationOnConnection);

                    ImGuiIV.HelpMarker("Allows connected API clients to reload scripts.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowRemoteReloadScripts", ref Config.AllowRemoteReloadScripts);

                    ImGuiIV.HelpMarker("Allows connected API clients to load scripts.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowRemoteLoadScripts", ref Config.AllowRemoteLoadScripts);

                    ImGuiIV.HelpMarker("Allows connected API clients to abort scripts.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowRemoteAbortScripts", ref Config.AllowRemoteAbortScripts);

                    ImGuiIV.HelpMarker(string.Format("Allows connected API clients to call GTA IV Native Functions like 'ADD_EXPLOSION' or 'SET_CHAR_COORDINATES'.{0}" +
                        "As you might can tell, this could be abused in some way. Turn this off to avoid other applications being able to call those Functions.", Environment.NewLine));
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowRemoteNativeFunctionCalls", ref Config.AllowRemoteNativeFunctionCalls);

                    ImGuiIV.HelpMarker("Allows connected API clients to send script commands to running scripts.");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowRemoteScriptCommands", ref Config.AllowRemoteScriptCommands);

                    ImGuiIV.HelpMarker("Allows connected API clients to read multiplayer session info (server name, player names).");
                    ImGuiIV.SameLine();
                    ImGuiIV.CheckBox("AllowRemoteSessionInfo", ref Config.AllowRemoteSessionInfo);

                    ImGuiIV.Dummy(new Vector2(0f, 4f));
                }
                /// @end CollapsingHeader

                ImGuiIV.EndTabItem();
            }
        }
        /// <summary>Draws one supporters tier. The list is copied first, since the supporters download fills it from another thread.</summary>
        private static void SupportersTierHeader(string label, List<string> supporters)
        {
            if (!ImGuiIV.CollapsingHeader(label))
                return;

            ImGuiIV.Spacing(2);

            string[] names = supporters.ToArray();
            if (names.Length == 0)
                ImGuiIV.TextUnformatted("No one here yet!");

            for (int i = 0; i < names.Length; i++)
                ImGuiIV.BulletText(ImText.ForFormatted(names[i]));

            ImGuiIV.Spacing(2);
        }
        private static void AboutTab()
        {
            /// @begin TabItem
            if (ImGuiIV.BeginTabItem("About"))
            {
                /// @separator

                /// @begin Image
                ImGuiIV.Image(ivsdkDotNetLogo, new Vector2(140f, 140f));
                /// @end Image

                /// @begin Child
                ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                ImGuiIV.BeginChild("child3", new Vector2(500f, 140f), eImGuiChildFlags.AlwaysUseWindowPadding, eImGuiWindowFlags.NoSavedSettings);
                {
                    /// @separator

                    /// @begin Text
#if DEBUG
                    ImGuiIV.TextUnformatted("IV-SDK .NET DEBUG Version {0}", CLR.CLRBridge.Version);
#elif PREVIEW
                    ImGuiIV.TextUnformatted("IV-SDK .NET PREVIEW Version {0}", CLR.CLRBridge.Version);
#else
                    ImGuiIV.TextUnformatted("IV-SDK .NET Release Version {0}", CLR.CLRBridge.Version);
#endif
                    /// @end Text

                    /// @begin Text
                    ImGuiIV.TextUnformatted("Made by ItsClonkAndre");
                    /// @end Text

                    /// @begin Text
                    ImGuiIV.Spacing(5);
                    ImGuiIV.AlignTextToFramePadding();
                    ImGuiIV.TextUnformatted("View this project on");
                    /// @end Text

                    /// @begin Button
                    ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                    WebPagePrompt.AskToOpenWebPageButton(true, "GitHub", Vector2.Zero, new Uri("https://github.com/ClonkAndre/IV-SDK-DotNet"));
                    /// @end Button

                    /// @begin Text
                    ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                    ImGuiIV.TextUnformatted("or");
                    /// @end Text

                    /// @begin Button
                    ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                    WebPagePrompt.AskToOpenWebPageButton(true, "gtaforums", Vector2.Zero, new Uri("https://gtaforums.com/topic/986510-iv-sdk-net/"));
                    /// @end Button

                    /// @begin Button
                    WebPagePrompt.AskToOpenWebPageButton(false, "Check out cool projects made with IV-SDK .NET", Vector2.Zero, new Uri("https://github.com/topics/iv-sdk-net"));
                    /// @end Button

                    /// @separator
                    ImGuiIV.EndChild();
                }
                /// @end Child

                /// @begin Button
                ImGuiIV.Spacing(3);
                if (ImGuiIV.Button("Check for updates"))
                {
                    Main.Instance.UpdateChecker.CheckForUpdates(false);
                }
                /// @end Button

                /// @begin Text
                ImGuiIV.TextUnformatted("Current IVSDKDotNetWrapper Version: {0}", CLR.CLRBridge.Version);
                /// @end Text

                /// @begin Text
                ImGuiIV.TextUnformatted("Current included ScriptHookDotNet Version: {0}", SHDNManager.CurrentSHDNVersion);
                /// @end Text

                /// @begin Separator
                ImGuiIV.Spacing(3);
                ImGuiIV.SeparatorText("Made possible with");
                /// @end Separator

                /// @begin Button
                WebPagePrompt.AskToOpenWebPageButton(false, "IV-SDK", new Vector2(200f, 0f), new Uri("https://github.com/Zolika1351/iv-sdk"));
                /// @end Button

                /// @begin Button
                ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                WebPagePrompt.AskToOpenWebPageButton(false, "InGameTimecycEditor", new Vector2(200f, 0f), new Uri("https://github.com/akifle47/InGameTimecycEditor"));
                /// @end Button

                /// @begin Button
                ImGuiIV.SameLine(0, 1 * ImGuiIV.GetStyle().ItemSpacing.X);
                WebPagePrompt.AskToOpenWebPageButton(false, "Dear ImGui", new Vector2(200f, 0f), new Uri("https://github.com/ocornut/imgui"));
                /// @end Button

                /// @begin Separator
                ImGuiIV.Spacing(5);
                ImGuiIV.SeparatorText("Epic Supporters!");
                /// @end Separator

                /// @begin Text
                ImGuiIV.TextUnformatted("Become a member today to have your name shown in one of the nodes below!");
                /// @end Text

                /// @begin Button
                WebPagePrompt.AskToOpenWebPageButton(false, "Visit Patreon", new Vector2(250f, 0f), new Uri("https://www.patreon.com/itsclonkandre"));
                ImGuiIV.SameLine();
                WebPagePrompt.AskToOpenWebPageButton(false, "Visit Ko-fi", new Vector2(250f, 0f), new Uri("https://ko-fi.com/itsclonkandre"));
                /// @end Button

                ImGuiIV.Spacing(2);
                SupportersTierHeader("Tier 3", Main.Instance.TierThreeSupporters);

                SupportersTierHeader("Tier 2", Main.Instance.TierTwoSupporters);

                SupportersTierHeader("Tier 1", Main.Instance.TierOneSupporters);

                /// @separator
                ImGuiIV.EndTabItem();
            }
            /// @end TabItem
        }

    }
}