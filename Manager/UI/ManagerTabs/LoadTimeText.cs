using System;

namespace Manager.UI.ManagerTabs
{
    internal static class LoadTimeText
    {

        /// <summary>"Last {kind} Load Occured: N Second(s)/Minute(s)/Hour(s) ago (time)".</summary>
        public static string Format(string kind, DateTime loadTime, DateTime now)
        {
            TimeSpan ago = now - loadTime;

            if (ago.TotalSeconds < 60d)
                return string.Format("Last {0} Load Occured: {1} Second(s) ago ({2})", kind, (int)ago.TotalSeconds, loadTime);
            if (ago.TotalMinutes < 60d)
                return string.Format("Last {0} Load Occured: {1} Minute(s) ago ({2})", kind, (int)ago.TotalMinutes, loadTime);
            return string.Format("Last {0} Load Occured: {1} Hour(s) ago ({2})", kind, (int)ago.TotalHours, loadTime);
        }

    }
}
