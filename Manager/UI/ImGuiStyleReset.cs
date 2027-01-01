using System;

using IVSDKDotNet;

using Manager.Classes;

namespace Manager.UI
{
    /// <summary>Sets the ImGui style back to the one chosen in the settings, because scripts and plugins can change it while they draw.</summary>
    internal static class ImGuiStyleReset
    {
        /// <summary>The theme from the settings. Dark when the name is not one of them.</summary>
        public static ImGuiTheme GetConfiguredTheme()
        {
            return Enum.TryParse(Config.ImGuiStyle, true, out ImGuiTheme theme) ? theme : ImGuiTheme.Dark;
        }

        public static void Apply()
        {
            switch (GetConfiguredTheme())
            {
                case ImGuiTheme.Classic:
                    ImGuiIV.StyleColorsClassic();
                    break;
                case ImGuiTheme.Light:
                    ImGuiIV.StyleColorsLight();
                    break;
                default:
                    ImGuiIV.StyleColorsDark();
                    break;
            }

            ImGuiIV.StyleLayoutDefault();
        }
    }
}
