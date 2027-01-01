using System;
using System.Collections.Generic;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Classes;
using Manager.Managers;
using Manager.UI.ImGuiHelpers;

namespace Manager.UI
{
    /// <summary>Draws the notifications in the corner of the screen.</summary>
    internal static class NotificationUI
    {

        #region Variables
        private static List<NotificationItem> items;
        // Notifications are added from any thread (script errors are reported from script threads) and drawn on the
        // render thread: every access to items locks itemsLock, drawing uses a snapshot.
        private static readonly object itemsLock = new object();
        #endregion

        #region Classes
        private sealed class NotificationItem
        {
            public readonly UserNotice Notice;
            public readonly DateTime RemoveAtUtc;

            // Animation stuff
            public bool FadeIn = true;
            public float Alpha;

            public NotificationItem(UserNotice notice)
            {
                Notice = notice;
                RemoveAtUtc = DateTime.UtcNow.AddSeconds(notice.SecondsVisible);
            }
        }
        #endregion

        #region Methods
        public static void Init()
        {
            lock (itemsLock)
                items = new List<NotificationItem>(4);
        }
        public static void Shutdown()
        {
            lock (itemsLock)
                items = null;
        }
        #endregion

        #region Functions
        /// <summary>Shows <paramref name="notice"/>, instead of an older one with the same tag.</summary>
        public static void Show(UserNotice notice)
        {
            if (!Config.ShowNotifications || string.IsNullOrEmpty(notice.Title))
                return;

            NotificationItem item = new NotificationItem(notice);

            lock (itemsLock)
            {
                if (items == null) // Not initialized or already shut down
                    return;

                int existing = string.IsNullOrEmpty(notice.Tag) ? -1 : items.FindIndex(x => x.Notice.Tag == notice.Tag);
                if (existing == -1)
                {
                    items.Add(item);
                    return;
                }

                item.Alpha = items[existing].Alpha; // already visible: do not fade in again
                items[existing] = item;
            }
        }

        private static Vector3 GetColorFromNotificationType(NotificationType type)
        {
            switch (type)
            {
                case NotificationType.Default:
                    {
                        Vector4 originalBorderColor = ImGuiIV.GetStyle().Colors[(int)eImGuiCol.Border];
                        return new Vector3(originalBorderColor.X, originalBorderColor.Y, originalBorderColor.Z);
                    }
                case NotificationType.Info:
                    return new Vector3(0.0f, 0.533f, 1.0f);
                case NotificationType.Warning:
                    return new Vector3(1.0f, 1.0f, 0.0f);
                case NotificationType.Error:
                    return new Vector3(1.0f, 0.0f, 0.0f);

            }

            return Vector3.One;
        }
        #endregion

        public static void DoUI()
        {
            NotificationItem[] toDraw;
            lock (itemsLock)
            {
                if (items == null)
                    return;

                items.RemoveAll(x => DateTime.UtcNow >= x.RemoveAtUtc);

                if (items.Count == 0)
                    return;

                toDraw = items.ToArray();
            }

            bool open = true;
            float y = 30f;

            for (int i = 0; i < toDraw.Length; i++)
            {
                NotificationItem item = toDraw[i];

                // Fading
                if (item.FadeIn)
                {
                    if (item.Alpha < 0.9f)
                    {
                        if (IVPlayerInfo.FindThePlayerPed() != UIntPtr.Zero)
                            item.Alpha += 1.8f * IVTimer.TimeStep;
                        else
                            item.Alpha += 1.0f * IVTimer.TimeStep;
                    }
                    else
                    {
                        item.FadeIn = false;
                    }
                }
                
                // Color stuff
                Vector4 originalTextColor = ImGuiIV.GetStyle().Colors[(int)eImGuiCol.Text];
                Vector3 notificationTypeColor = GetColorFromNotificationType(item.Notice.Type);

                ImGuiIV.PushStyleColor(eImGuiCol.Text,      new Vector4(originalTextColor.X, originalTextColor.Y, originalTextColor.Z, item.Alpha));
                ImGuiIV.PushStyleColor(eImGuiCol.Border,    new Vector4(notificationTypeColor, item.Alpha));
                ImGuiIV.PushStyleColor(eImGuiCol.Separator, new Vector4(notificationTypeColor, item.Alpha));

                ImGuiIV.PushStyleVar(eImGuiStyleVar.WindowPadding, new Vector2(10f));

                ImGuiIV.SetNextWindowBgAlpha(item.Alpha);

                // Begin Notification UI
                {
                    ImGuiIV.Begin(string.Format("##IVSDKDotNetNotification_{0}", i), ref open, eImGuiWindowFlags.NoDecoration | eImGuiWindowFlags.NoInputs | eImGuiWindowFlags.NoNavFocus | eImGuiWindowFlags.NoFocusOnAppearing, eImGuiWindowFlagsEx.NoMouseEnable);

                    ImGuiIV.Text(ImText.ForFormatted(item.Notice.Title));

                    ImGuiIV.Separator();
                    ImGuiIV.Spacing();

                    ImGuiIV.Text(ImText.ForFormatted(item.Notice.Description));

                    if (!string.IsNullOrEmpty(item.Notice.Details))
                        ImGuiIV.Text(ImText.ForFormatted(item.Notice.Details));

                    ImGuiIV.Dummy();

                    ImGuiIV.SetWindowPos(new Vector2(38f, y));
                    y += ImGuiIV.GetWindowSize().Y + 8f; // they do not all have the same height

                    ImGuiIV.End();
                }

                ImGuiIV.PopStyleVar();
                ImGuiIV.PopStyleColor(3);
            }
        }

    }
}
