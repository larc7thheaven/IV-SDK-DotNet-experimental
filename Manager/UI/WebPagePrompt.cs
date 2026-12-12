using System;
using System.Diagnostics;
using System.Numerics;

using IVSDKDotNet;

namespace Manager.UI
{
    /// <summary>Buttons and popups that ask before opening a web page.</summary>
    internal static class WebPagePrompt
    {
        public static void AskToOpenWebPageButton(bool useSmallButton, string buttonText, Vector2 size, Uri uri)
        {
            string id = "Open " + uri.ToString();

            if (useSmallButton)
            {
                if (ImGuiIV.SmallButton(buttonText))
                    ImGuiIV.OpenPopup(id);
            }
            else
            {
                if (ImGuiIV.Button(buttonText, size))
                    ImGuiIV.OpenPopup(id);
            }

            AskToOpenWebPage(id, uri);
        }
        public static void AskToOpenWebPage(string name, Uri uri)
        {
            if (uri == null)
                return;

            ImGuiIV.CreateSimplePopupDialog(name, string.Format("This link takes you to {1} ({2}).{0}Do you want to go there?", Environment.NewLine, uri.Host, uri), true, true, true, "Yes", "No", () => Process.Start(uri.ToString()), null);
        }
    }
}
