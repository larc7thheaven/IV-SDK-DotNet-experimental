using System;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.UI.ManagerTabs;

namespace Manager.UI
{
    /// <summary>The manager window.</summary>
    internal static class ManagerUI
    {

        public static bool IsConfigUIOpened;

        public static void DoUI(IntPtr devicePtr)
        {
            PublicFieldsWindow.DrawAll();

            if (!IsConfigUIOpened)
                return;

            ImGuiIV.SetNextWindowSize(new Vector2(800f, 800f), eImGuiCond.FirstUseEver);
            if (ImGuiIV.Begin("IV-SDK .NET Manager###ManagerDesign", ref IsConfigUIOpened) && ImGuiIV.BeginTabBar("tabBar1"))
            {
#if DEBUG
                DebugTab.Draw(devicePtr);
#endif
                ScriptsTab.Draw();
                PluginsTab.Draw(devicePtr);
                SettingsTab.Draw();
                AboutTab.Draw();

                ImGuiIV.EndTabBar();
            }
            ImGuiIV.End();
        }

    }
}
