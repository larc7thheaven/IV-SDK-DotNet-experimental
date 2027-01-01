using IVSDKDotNet;

namespace Manager.Classes
{
    /// <summary>Sets the ImGui style back to the one chosen in the settings, because scripts and plugins can change it while they draw.</summary>
    internal static class ImGuiStyleReset
    {
        public static void Apply()
        {
            switch (Config.ImGuiStyle.ToLowerInvariant())
            {
                case "classic":
                    ImGuiIV.StyleColorsClassic();
                    break;
                case "light":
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
