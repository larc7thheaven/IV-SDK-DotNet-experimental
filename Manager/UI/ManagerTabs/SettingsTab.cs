using System;
using System.Linq;
using System.Numerics;

using IVSDKDotNet;

using Manager.Classes;
using Manager.Managers;

namespace Manager.UI.ManagerTabs
{
    /// <summary>Edits the config.ini.</summary>
    internal static class SettingsTab
    {
        private static readonly string[] themeNames = Enum.GetNames(typeof(ImGuiTheme)); // in the order of their values

        public static void Draw()
        {
            if (!ImGuiIV.BeginTabItem("Settings"))
                return;

            ImGuiIV.TextUnformatted("Change some IV-SDK .NET settings.");

            ImGuiIV.Spacing(3);
            if (ImGuiIV.Button("Save settings", new Vector2(210f, 0f)))
                Save();

            ImGuiIV.SameLine();
            if (ImGuiIV.Button("Restore default settings", new Vector2(210f, 0f)))
                ImGuiIV.OpenPopup("Restore default settings?");

            ImGuiIV.CreateSimplePopupDialog("Restore default settings?", string.Format("This will reset all settings to its default value and will save the file.{0}" +
                "Are you sure you want to restore the default settings?", Environment.NewLine), true, true, true, "Yes", "No", () =>
                {
                    Config.RestoreDefaults();
                    Save();
                }, () => ImGuiIV.CloseCurrentPopup());

            foreach (IGrouping<string, Setting> section in Config.SavedSettings.GroupBy(x => x.Section))
            {
                if (!ImGuiIV.CollapsingHeader(section.Key))
                    continue;

                if (section.Key == "Keys")
                    DrawKeyNamesHelp();

                ImGuiIV.Spacing(2);

                foreach (Setting setting in section)
                    DrawSetting(setting);

                ImGuiIV.Dummy(new Vector2(0f, 4f));
            }

            ImGuiIV.EndTabItem();
        }

        private static void DrawKeyNamesHelp()
        {
            WebPagePrompt.AskToOpenWebPageButton(true, "Click here to find a list of all key names (Links to docs.microsoft.com).", Vector2.Zero, new Uri("https://docs.microsoft.com/en-us/dotnet/api/system.windows.forms.keys?view=windowsdesktop-6.0"));
            ImGuiIV.TextUnformatted("Recommended modifiers that can be used with all keys: Control, Alt, Shift.");
        }

        private static void DrawSetting(Setting setting)
        {
            ImGuiIV.HelpMarker(setting.Help);
            ImGuiIV.SameLine();
            ImGuiIV.SetNextItemWidth(200);

            switch (setting)
            {
                case Setting<bool> flag:
                    bool isOn = flag.Value;
                    if (ImGuiIV.CheckBox(flag.Key, ref isOn))
                        flag.Value = isOn;
                    break;
                case Setting<string> text:
                    string newText = text.Value;
                    if (ImGuiIV.InputText(text.Key, ref newText))
                        text.Value = newText;
                    break;
                case Setting<float> scale:
                    float newScale = scale.Value;
                    if (ImGuiIV.DragFloat(scale.Key, ref newScale, 0.01f, Config.MinimumFontScale, Config.MaximumFontScale))
                        scale.Value = newScale;
                    break;
                case Setting<ushort> number:
                    int newNumber = number.Value;
                    if (ImGuiIV.DragInt(number.Key, ref newNumber, 1f, 1, ushort.MaxValue))
                        number.Value = (ushort)Math.Max(1, Math.Min(ushort.MaxValue, newNumber)); // a typed value ignores the limits
                    break;
                case Setting<ImGuiTheme> theme:
                    int selected = (int)theme.Value;
                    if (ImGuiIV.Combo(theme.Key, ref selected, themeNames))
                        theme.Value = (ImGuiTheme)selected;
                    break;
                default:
                    throw new NotSupportedException("The settings tab cannot edit " + setting.GetType());
            }
        }

        private static void Save()
        {
            if (!Config.SaveSettings())
                UserNotices.Notify(NotificationType.Error, 7d, "The settings could not be saved", "Check the IV-SDK .NET console for more details.", "SETTINGS_NOT_SAVED");
        }

    }
}
