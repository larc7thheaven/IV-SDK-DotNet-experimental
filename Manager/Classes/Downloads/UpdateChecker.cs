using System;
using System.IO;
using System.Net;

namespace Manager.Classes.Downloads
{
    /// <summary>Downloads the version number of the latest release and compares it with the running one.</summary>
    public class UpdateChecker
    {

        #region Variables
        private readonly WebClient webClient;
        private readonly string currentVersion;
        private readonly string versionDownloadURL;
        private bool silentCheck;
        #endregion

        #region Structs
        public readonly struct VersionCheckInfo
        {
            /// <summary>The newer version, or null when there is none.</summary>
            public string NewVersion { get; }
            public bool NewVersionAvailable => NewVersion != null;
            public bool IsSilentCheck { get; }

            public VersionCheckInfo(string newVersion, bool isSilentCheck)
            {
                NewVersion = newVersion;
                IsSilentCheck = isSilentCheck;
            }
        }
        #endregion

        #region Events
        public event Action<VersionCheckInfo> VersionCheckCompleted;
        public event Action<Exception> VersionCheckFailed;
        #endregion

        #region Constructor
        public UpdateChecker(string currentVersion, string versionDownloadURL)
        {
            this.currentVersion = currentVersion;
            this.versionDownloadURL = versionDownloadURL;

            webClient = new WebClient();
            webClient.DownloadStringCompleted += WebClient_DownloadStringCompleted;
        }
        #endregion

        #region Methods
        private void WebClient_DownloadStringCompleted(object sender, DownloadStringCompletedEventArgs e)
        {
            if (e.Error != null)
                VersionCheckFailed?.Invoke(e.Error);
            else if (e.Cancelled)
                VersionCheckFailed?.Invoke(new OperationCanceledException("The download of the version info was cancelled."));
            else if (!VersionHelper.IsVersion(e.Result)) // For example the login page of a hotel network
                VersionCheckFailed?.Invoke(new InvalidDataException("The downloaded version info is not a version number."));
            else
                VersionCheckCompleted?.Invoke(Compare(currentVersion, e.Result, silentCheck));
        }

        /// <param name="silent">Passed on to <see cref="VersionCheckCompleted"/>: the user did not ask for this check.</param>
        public void CheckForUpdates(bool silent)
        {
            try
            {
                silentCheck = silent;
                // Add TLS 1.2 (.NET Framework 4.7.2 may default to older protocols) without removing what the process already allows
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                webClient.DownloadStringAsync(new Uri(versionDownloadURL));
            }
            catch (Exception ex)
            {
                // For example while another check is still running
                VersionCheckFailed?.Invoke(ex);
            }
        }
        #endregion

        #region Functions
        /// <param name="downloadedVersion">The content of the version file.</param>
        public static VersionCheckInfo Compare(string currentVersion, string downloadedVersion, bool isSilentCheck)
        {
            string latestVersion = downloadedVersion.Trim();
            bool isNewer = VersionHelper.CompareVersions(currentVersion, latestVersion) < 0;

            return new VersionCheckInfo(isNewer ? latestVersion : null, isSilentCheck);
        }
        #endregion

    }
}
