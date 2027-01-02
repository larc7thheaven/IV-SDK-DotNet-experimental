using System;
using System.Collections.Generic;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Internal;

using Manager.Downloads;
using Manager.ScriptHookDotNet;
using Manager.UI.ImGuiHelpers;

namespace Manager.UI.ManagerTabs
{
    /// <summary>Version, links and supporters.</summary>
    internal static class AboutTab
    {

        private static IntPtr logo;

        private static UpdateChecker updateChecker;
        private static SupportersDownload supporters;

        public static void Init(UpdateChecker updateChecker, SupportersDownload supporters)
        {
            AboutTab.updateChecker = updateChecker;
            AboutTab.supporters = supporters;
        }

        private static void DrawSupporters(int tier)
        {
            if (!ImGuiIV.CollapsingHeader(string.Format("Tier {0}", tier)))
                return;

            ImGuiIV.Spacing(2);

            IReadOnlyList<string> names = supporters.GetTier(tier);
            if (names.Count == 0)
                ImGuiIV.TextUnformatted("No one here yet!");

            foreach (string name in names)
                ImGuiIV.BulletText(ImText.ForFormatted(name));

            ImGuiIV.Spacing(2);
        }
        public static void Draw()
        {
            if (!ImGuiIV.BeginTabItem("About"))
                return;

            if (logo == IntPtr.Zero)
                logo = ManagerAccess.CreateTextureFromMemory(Properties.Resources.ivsdkdotnet_logo_small);
            ImGuiIV.Image(logo, new Vector2(140f, 140f));

            ImGuiIV.SameLine();
            ImGuiIV.BeginChild("child3", new Vector2(500f, 190f), eImGuiChildFlags.AlwaysUseWindowPadding, eImGuiWindowFlags.NoSavedSettings);
            {
#if DEBUG
                ImGuiIV.TextUnformatted("IV-SDK .NET DEBUG Version {0}", CLR.CLRBridge.Version);
#elif PREVIEW
                ImGuiIV.TextUnformatted("IV-SDK .NET PREVIEW Version {0}", CLR.CLRBridge.Version);
#else
                ImGuiIV.TextUnformatted("IV-SDK .NET Release Version {0}", CLR.CLRBridge.Version);
#endif

                ImGuiIV.TextUnformatted("Made by ItsClonkAndre");
                ImGuiIV.TextUnformatted("Complete Edition port by larc7thheaven");

                ImGuiIV.Spacing(5);
                ImGuiIV.AlignTextToFramePadding();
                ImGuiIV.TextUnformatted("View this project on");

                ImGuiIV.SameLine();
                WebPagePrompt.SmallLinkButton("GitHub", new Uri("https://github.com/ClonkAndre/IV-SDK-DotNet"));

                ImGuiIV.SameLine();
                ImGuiIV.TextUnformatted("or");

                ImGuiIV.SameLine();
                WebPagePrompt.SmallLinkButton("gtaforums", new Uri("https://gtaforums.com/topic/986510-iv-sdk-net/"));

                WebPagePrompt.LinkButton("Complete Edition port on GitHub", new Uri("https://github.com/larc7thheaven/IV-SDK-DotNet-experimental"));

                WebPagePrompt.LinkButton("Check out cool projects made with IV-SDK .NET", new Uri("https://github.com/topics/iv-sdk-net"));

                ImGuiIV.EndChild();
            }

            ImGuiIV.Spacing(3);
            if (ImGuiIV.Button("Check for updates"))
            {
                updateChecker.CheckForUpdates(false);
            }

            ImGuiIV.TextUnformatted("Current IVSDKDotNetWrapper Version: {0}", CLR.CLRBridge.Version);

            ImGuiIV.TextUnformatted("Current included ScriptHookDotNet Version: {0}", SHDNManager.CurrentSHDNVersion);

            ImGuiIV.Spacing(3);
            ImGuiIV.SeparatorText("Made possible with");

            WebPagePrompt.LinkButton("IV-SDK", new Uri("https://github.com/Zolika1351/iv-sdk"), new Vector2(200f, 0f));

            ImGuiIV.SameLine();
            WebPagePrompt.LinkButton("InGameTimecycEditor", new Uri("https://github.com/akifle47/InGameTimecycEditor"), new Vector2(200f, 0f));

            ImGuiIV.SameLine();
            WebPagePrompt.LinkButton("Dear ImGui", new Uri("https://github.com/ocornut/imgui"), new Vector2(200f, 0f));

            ImGuiIV.Spacing(5);
            ImGuiIV.SeparatorText("Epic Supporters!");

            ImGuiIV.TextUnformatted("Become a member today to have your name shown in one of the nodes below!");

            WebPagePrompt.LinkButton("Visit Patreon", new Uri("https://www.patreon.com/itsclonkandre"), new Vector2(250f, 0f));
            ImGuiIV.SameLine();
            WebPagePrompt.LinkButton("Visit Ko-fi", new Uri("https://ko-fi.com/itsclonkandre"), new Vector2(250f, 0f));

            ImGuiIV.Spacing(2);
            DrawSupporters(3);
            DrawSupporters(2);
            DrawSupporters(1);

            ImGuiIV.EndTabItem();
        }

    }
}
