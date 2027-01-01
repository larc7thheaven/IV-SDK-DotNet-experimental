using IVSDKDotNet;

using Manager.Configuration;

namespace Manager.UI
{
    /// <summary>Sets the ImGui style back to the one chosen in the settings, because scripts and plugins can change it while they draw.</summary>
    internal static class ImGuiStyleReset
    {
        public static void Apply()
        {
            switch (Config.Theme)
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
