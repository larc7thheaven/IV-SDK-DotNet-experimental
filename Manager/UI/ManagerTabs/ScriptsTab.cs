using System;
using System.Drawing;
using System.Linq;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Common;
using Manager.Scripts;
using Manager.Tasks;
using Manager.Threading;
using Manager.UI.ImGuiHelpers;

namespace Manager.UI.ManagerTabs
{
    /// <summary>Shows all active scripts and lets the user abort, reload and pause them.</summary>
    internal static class ScriptsTab
    {

        #region Filter
        private static bool showIVSDKDotNetScripts = true;
        private static bool showScriptHookDotNetScripts = true;
        private static bool showOnlyConstructedScripts = true;
        private static string scriptNameFilter;
        #endregion

        private static bool PassesScriptFilter(FoundScript fs)
        {
            // Being aborted (on another thread): about to leave the list
            if (fs.WasAbortStarted())
                return false;

            if (showOnlyConstructedScripts && !fs.WasConstructed())
                return false;

            if (fs.IsIVSDKDotNetScript ? !showIVSDKDotNetScripts : !showScriptHookDotNetScripts)
                return false;

            if (string.IsNullOrWhiteSpace(scriptNameFilter))
                return true;

            return fs.GetEntryPointName().IndexOf(scriptNameFilter, StringComparison.OrdinalIgnoreCase) != -1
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

                bool showPublicFields = PublicFieldsWindow.IsOpen(fs);
                if (ImGuiIV.CheckBox("Show public field(s)", ref showPublicFields))
                    PublicFieldsWindow.SetOpen(fs, showPublicFields);

                ImGuiIV.Spacing(4);
                ImGuiIV.SeparatorText("Registered Stuff");

                DrawRegisteredList("console command(s)", fs.ConsoleCommands.Count, fs.ID, () =>
                {
                    foreach (string key in fs.ConsoleCommands.Keys.ToArray())
                        ImGuiIV.BulletText(ImText.ForFormatted(key));
                });
                DrawRegisteredList("phone number(s)", fs.BoundPhoneNumbers.Count, fs.ID, () =>
                {
                    foreach (string key in fs.BoundPhoneNumbers.Keys.ToArray())
                        ImGuiIV.BulletText(ImText.ForFormatted(key));
                });
                DrawRegisteredList("texture(s)", fs.GetTexturesSnapshot().Length, fs.ID, () => DrawTextureGrid(fs.GetTexturesSnapshot()));
            }

            ImGuiIV.Spacing(3);
        }

        private static void DrawScriptControls(FoundScript fs, bool constructed)
        {
            ImGuiIV.SeparatorText("Control");

            if (ImGuiIV.Button("Abort this script", new Vector2(150f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() =>
                {
                    if (!fs.RemovedFromManager) // clicked twice, or it stopped meanwhile
                        ScriptManager.AbortScript(fs, AbortReason.Manual, false, forceAbort: true);
                });
            }

            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Reload this script", new Vector2(170f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() =>
                {
                    if (fs.RemovedFromManager) // clicked twice, or it stopped meanwhile
                        return;

                    string fullPath = fs.TheFileInfo.FullPath;
                    string actualName = fs.GetEntryPointName();

                    if (!ScriptManager.AbortScript(fs, AbortReason.Manual, true, forceAbort: true))
                        Logger.LogWarningEx("Failed to abort script '{0}'!", actualName);
                    else if (!ScriptLoader.LoadAssembly(fullPath))
                        Logger.LogWarningEx("Failed to reload script '{0}'!", actualName);
                });
            }

            if (constructed)
            {
                ImGuiIV.SameLine();
                if (ImGuiIV.Button(fs.IsPaused ? "Resume this script" : "Pause this script", new Vector2(170f, 0f)))
                    fs.IsPaused = !fs.IsPaused;
            }
        }

        private static void DrawScriptDetailsTable(FoundScript fs)
        {
            if (!ImGuiIV.BeginTable("table2", 2, eImGuiTableFlags.BordersInnerH | eImGuiTableFlags.BordersInnerV | eImGuiTableFlags.BordersOuterH | eImGuiTableFlags.BordersOuterV))
                return;

            ImGuiIV.TableSetupColumn("Property", eImGuiTableColumnFlags.WidthFixed, 150);
            ImGuiIV.TableSetupColumn("Value");
            ImGuiIV.TableHeadersRow();

            DrawDetail("Type", fs.ScriptType);
            DrawDetail("ID", fs.ID);
            DrawDetail("Actual Name", fs.GetEntryPointName());
            DrawDetail("File Name", fs.TheFileInfo.FileName);
            DrawDetail("Path", fs.TheFileInfo.FullPath);
            ImGuiIV.SetItemTooltip(ImText.ForFormatted(fs.TheFileInfo.FullPath));
            DrawDetail("Active Tasks", TaskManager.GetActiveTasksCountOf(fs.ID));
            DrawDetail("Uses Threaded Tick", fs.ThreadID != -1);
            if (fs.GetTheScriptObject() is Script script)
                DrawDetail("No Abort Forced", script.ForceNoAbort);
            DrawDetail("Was Constructed", fs.WasConstructed());
            DrawDetail("Is Ready", fs.IsReady());
            DrawDetail("Is Running", fs.Running);
            DrawDetail("Is Paused", fs.IsPaused);

            ImGuiIV.EndTable();
        }
        private static void DrawDetail(string name, object value)
        {
            ImGuiIV.TableNextRow(0, 0);
            ImGuiIV.TableSetColumnIndex(0);
            ImGuiIV.TextUnformatted(name);
            ImGuiIV.TableSetColumnIndex(1);
            ImGuiIV.TextUnformatted(ImText.ForUnformatted(value.ToString()));
        }

        /// <summary>
        /// Draws a "N registered X" collapsing header that is disabled when empty. <paramref name="count"/> is read once, so a script
        /// thread registering something meanwhile cannot unbalance BeginDisabled/EndDisabled.
        /// </summary>
        private static void DrawRegisteredList(string itemsLabel, int count, Guid scriptId, Action drawItems)
        {
            bool empty = count == 0;
            if (empty)
                ImGuiIV.BeginDisabled();

            if (ImGuiIV.CollapsingHeader(string.Format("{0} registered {1}##{2}", count, itemsLabel, scriptId)) && !empty)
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

        public static void Draw()
        {
            if (!ImGuiIV.BeginTabItem("Scripts"))
                return;

            ImGuiIV.SeparatorText("Details");

            ImGuiIV.TextUnformatted(string.Format("Active IV-SDK .NET Scripts: {0}", ScriptManager.GetIVSDKDotNetScripts().Length));

            ImGuiIV.TextUnformatted(string.Format("Active ScriptHookDotNet Scripts: {0}", ScriptManager.GetScriptHookDotNetScripts().Length));

            ImGuiIV.TextUnformatted(LoadTimeText.Format("Script", ScriptLoader.LastLoadTime, DateTime.Now));

            ImGuiIV.Spacing(3);
            ImGuiIV.SeparatorText("Control");

            if (ImGuiIV.Button("Abort all Scripts", new Vector2(150f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() => ScriptManager.AbortScripts(null, AbortReason.Manual));
            }

            ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
            ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Vertical);

            ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
            if (ImGuiIV.Button("Abort all IV-SDK .NET Scripts", new Vector2(250f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() => ScriptManager.AbortScripts(ScriptType.IVSDKDotNet, AbortReason.Manual));
            }

            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Abort all ScriptHookDotNet Scripts", new Vector2(290f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() => ScriptManager.AbortScripts(ScriptType.ScriptHookDotNet, AbortReason.Manual));
            }

            ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Horizontal);

            if (ImGuiIV.Button("Reload all Scripts", new Vector2(150f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() => ScriptLoader.ReloadAllScripts());
            }

            ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
            ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Vertical);

            ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);
            if (ImGuiIV.Button("Reload all IV-SDK .NET Scripts", new Vector2(250f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() => ScriptLoader.ReloadIVSDKDotNetScripts());
            }

            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Reload all ScriptHookDotNet Scripts", new Vector2(290f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() => ScriptLoader.ReloadSHDNScripts());
            }

            ImGuiIV.Spacing(3);
            ImGuiIV.SeparatorText("Active Scripts");

            ImGuiIV.CheckBox("Show IV-SDK .NET scripts", ref showIVSDKDotNetScripts);

            ImGuiIV.SameLine(0, 2 * ImGuiIV.GetStyle().ItemSpacing.X);
            ImGuiIV.CheckBox("Show ScriptHookDotNet scripts", ref showScriptHookDotNetScripts);

            ImGuiIV.SameLine(0, 2 * ImGuiIV.GetStyle().ItemSpacing.X);
            ImGuiIV.CheckBox("Show constructed scripts only", ref showOnlyConstructedScripts);

            ImGuiIV.TextUnformatted("Search for scripts by file name or actual name");

            ImGuiIV.SetNextItemWidth(350);
            ImGuiIV.InputText("##scriptNameFilterInputText", ref scriptNameFilter);

            ImGuiIV.Spacing(3);
            ImGuiIV.SeparatorEx(eImGuiSeparatorFlags.Horizontal);

            if (ScriptManager.GetActiveScriptsCount() == 0)
            {
                ImGuiIV.TextDisabled("There are currently no active scripts.");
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

            ImGuiIV.EndTabItem();
        }

    }
}
