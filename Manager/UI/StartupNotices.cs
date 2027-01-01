using System;
using System.IO;

#if PREVIEW
using IVSDKDotNet;
#endif

using Manager.Common;

namespace Manager.UI
{
    /// <summary>The messages that are shown once: after the installation, and for each preview version.</summary>
    internal static class StartupNotices
    {

        public static void ShowWelcomeOnFirstStart()
        {
            string path = Path.Combine(CLR.CLRBridge.IVSDKDotNetDataPath, "noFirstStart.dat");

            if (File.Exists(path))
                return;

            try
            {
                File.WriteAllText(path, string.Empty);
            }
            catch (Exception ex)
            {
                Logger.LogWarningEx("Could not create {0}, so the welcome message will be shown again. Details: {1}", path, ex.Message);
            }

            UserNotices.Prompt(new UserPrompt()
            {
                Title = "Welcome to IV-SDK .NET!",
                Text = "It looks like this is your first time using IV-SDK .NET. " +
                    "To get started, check out the official documentation to learn everything about IV-SDK .NET.",
                ConfirmText = "Understood",
                AlternativeText = "View Documentation",
                OnAlternative = WebPagePrompt.OpenDocumentation
            });
        }

#if PREVIEW
        public static void ShowPreviewNoticeOncePerVersion()
        {
            const string section = "Preview";
            const string key = "Version";

            string currentVersion = CLR.CLRBridge.Version.ToString();
            string path = Path.Combine(CLR.CLRBridge.IVSDKDotNetDataPath, "preview.dat");

            try
            {
                if (!File.Exists(path))
                    File.WriteAllText(path, string.Empty);
            }
            catch (Exception ex)
            {
                // It could not be remembered that the notice was shown
                Logger.LogWarningEx("Could not create {0}, so the preview notice is not shown. Details: {1}", path, ex.Message);
                return;
            }

            SettingsFile file = new SettingsFile(path);
            file.Load();
            file.AddSection(section);
            file.AddKeyToSection(section, key);

            if (file.GetValue(section, key, "0") == currentVersion)
                return;

            UserNotices.Prompt(new UserPrompt()
            {
                Title = "IV-SDK .NET Preview Version",
                Text = string.Format("This is a preview version of IV-SDK .NET v{1}, which means it's only meant to be a preview of what to expect in the final update.{0}" +
                    "You usually only get this preview when you got an active Patreon/Ko-fi subscription. So if that's the case, thank you!{0}" +
                    "If you got this preview build from somewhere else, maybe consider supporting my work and get access to more preview stuff!{0}{0}" +
                    "If you encounter any bugs or got any suggestions, be sure to share them on my discord server or on the gtaforums IV-SDK .NET thread!", Environment.NewLine, currentVersion),
                ConfirmText = "Understood",
                OnConfirm = () =>
                {
                    file.SetValue(section, key, currentVersion);
                    file.Save();
                }
            });
        }
#endif

    }
}
