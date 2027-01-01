using System;

using Manager.Classes.Downloads;
using Manager.Managers;

namespace Manager.UI
{
    /// <summary>Tells the user what the update check found.</summary>
    internal static class UpdateNotices
    {
        public static void ShowResultsOf(UpdateChecker updateChecker)
        {
            updateChecker.VersionCheckFailed += OnVersionCheckFailed;
            updateChecker.VersionCheckCompleted += OnVersionCheckCompleted;
        }

        private static void OnVersionCheckFailed(Exception e)
        {
            UserNotices.Notify(NotificationType.Error, 5d, "An error occured while checking for IV-SDK .NET updates", "Check the IV-SDK .NET console for more details.", "UPDATE_CHECK_FAILED");
            Logger.LogErrorEx("Error while checking for updates. Details: {0}", e);
        }
        private static void OnVersionCheckCompleted(UpdateChecker.VersionCheckInfo result)
        {
            if (result.NewVersionAvailable)
            {
                UserNotices.Notify(NotificationType.Default, 7d, "New IV-SDK .NET update available!", string.Format("Version {0} of IV-SDK .NET is available to download.", result.NewVersion), "NEW_UPDATE_AVAILABLE");
                Logger.LogEx("Version {0} of IV-SDK .NET is available!", result.NewVersion);
            }
            else
            {
                Logger.Log("There is currently no new IV-SDK .NET update available.");

                if (!result.IsSilentCheck)
                    UserNotices.Notify(NotificationType.Default, 7d, "No new IV-SDK .NET update available", "There is currently no new IV-SDK .NET update available.", "NO_NEW_UPDATE_AVAILABLE");
            }
        }
    }
}
