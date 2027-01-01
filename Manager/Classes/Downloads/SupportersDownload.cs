using System;
using System.Collections.Generic;
using System.Net;

using Newtonsoft.Json;

namespace Manager.Classes.Downloads
{
    /// <summary>Downloads the names of the Patreon / Ko-fi supporters for the About tab, one tier after the other.</summary>
    internal sealed class SupportersDownload
    {

        #region Variables
        private static readonly string[] tierUrls =
        {
            "https://www.dropbox.com/scl/fi/ml4gx8sgzmznru5llcqpm/TierOneSupporter.json?rlkey=wldl4y6swfb2oy96h763grft3&dl=1",
            "https://www.dropbox.com/scl/fi/lvt1vd1uvkn7noalsw483/TierTwoSupporter.json?rlkey=7kdoynmiep0nilnyqqbib4s1e&dl=1",
            "https://www.dropbox.com/scl/fi/6ey0rb7uib8bxd8t0suy3/TierThreeSupporter.json?rlkey=33svhsggspdvbwdnpcnx684j4&dl=1"
        };

        private readonly WebClient webClient = new WebClient();
        // Whole lists are replaced, never changed: the download finishes on another thread than the one that draws them
        private readonly IReadOnlyList<string>[] tiers = new IReadOnlyList<string>[tierUrls.Length];
        #endregion

        #region Constructor
        public SupportersDownload()
        {
            for (int i = 0; i < tiers.Length; i++)
                tiers[i] = new string[0];

            webClient.DownloadStringCompleted += WebClient_DownloadStringCompleted;
        }
        #endregion

        #region Methods
        public void Start()
        {
            Download(0);
        }
        private void Download(int tierIndex)
        {
            try
            {
                webClient.DownloadStringAsync(new Uri(tierUrls[tierIndex]), tierIndex);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("Could not download the tier {0} supporters list. Details: {1}", tierIndex + 1, ex);
            }
        }
        private void WebClient_DownloadStringCompleted(object sender, DownloadStringCompletedEventArgs e)
        {
            int tierIndex = (int)e.UserState;

            if (e.Cancelled || e.Error != null)
            {
                Logger.LogWarningEx("Could not download the tier {0} supporters list: {1}", tierIndex + 1, e.Error == null ? "cancelled" : e.Error.Message);
                return;
            }

            tiers[tierIndex] = Parse(e.Result, tierIndex + 1);

            if (tierIndex + 1 < tierUrls.Length)
                Download(tierIndex + 1);
        }
        #endregion

        #region Functions
        /// <param name="tier">1 to 3.</param>
        public IReadOnlyList<string> GetTier(int tier)
        {
            return tiers[tier - 1];
        }

        /// <summary>Reads a JSON array of names. An unreadable list is logged and counts as empty.</summary>
        public static IReadOnlyList<string> Parse(string json, int tier)
        {
            try
            {
                return JsonConvert.DeserializeObject<string[]>(json) ?? new string[0];
            }
            catch (JsonException ex)
            {
                Logger.LogWarningEx("Could not read the tier {0} supporters list: {1}", tier, ex.Message);
                return new string[0];
            }
        }
        #endregion

    }
}
