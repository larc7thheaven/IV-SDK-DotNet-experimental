using System;
using System.Diagnostics;
using System.Numerics;

using IVSDKDotNet;

namespace Manager.UI
{
    /// <summary>Buttons and popups that ask before opening a web page.</summary>
    internal static class WebPagePrompt
    {
        public static void LinkButton(string text, Uri uri, Vector2 size = default(Vector2))
        {
            AskAfterClick(ImGuiIV.Button(text, size), uri);
        }
        public static void SmallLinkButton(string text, Uri uri)
        {
            AskAfterClick(ImGuiIV.SmallButton(text), uri);
        }
        private static void AskAfterClick(bool wasClicked, Uri uri)
        {
            string popup = "Open " + uri;

            if (wasClicked)
                ImGuiIV.OpenPopup(popup);

            ImGuiIV.CreateSimplePopupDialog(popup, string.Format("This link takes you to {1} ({2}).{0}Do you want to go there?", Environment.NewLine, uri.Host, uri), true, true, true, "Yes", "No", () => OpenWebPage(uri), null);
        }

        public static void OpenDocumentation()
        {
            OpenWebPage(new Uri("https://github.com/ClonkAndre/IV-SDK-DotNet/blob/main/Documentation/Home.md"));
        }
        public static void OpenWebPage(Uri uri)
        {
            try
            {
                Process.Start(uri.ToString());
            }
            catch (Exception ex)
            {
                // Without a default browser. This runs while the window is drawn: the rest of the frame would be missing.
                Logger.LogWarningEx("Could not open {0}: {1}", uri, ex.Message);
            }
        }
    }
}
