using System;
using System.Numerics;

namespace Manager.Managers
{
    /// <summary>A message for the notification corner.</summary>
    internal sealed class UserNotice
    {
        public NotificationType Type;
        public DateTime ShowUntil;
        public string Title;
        public string Description;
        /// <summary>Extra text (for example a possible solution), or null.</summary>
        public string Details;
        /// <summary>Notifications with the same tag replace each other; null for none.</summary>
        public string Tag;
    }

    /// <summary>A message box the user has to answer. A null <see cref="AlternativeText"/> means a single button.</summary>
    internal sealed class UserPrompt
    {
        public string Title;
        public string Text;
        /// <summary>Window size; zero lets the UI choose.</summary>
        public Vector2 Size;
        public string ConfirmText = "OK";
        public string AlternativeText;
        public Action OnConfirm;
        public Action OnAlternative;
    }

    /// <summary>
    /// What the managers want the user to see. The managers only raise these events and stay independent of the UI;
    /// Main forwards them to NotificationUI and its popup queue.
    /// </summary>
    internal static class UserNotices
    {

        public static event Action<UserNotice> NotificationRequested;
        public static event Action<UserPrompt> PromptRequested;

        public static void Notify(NotificationType type, double secondsVisible, string title, string description, string tag, string details = null)
        {
            NotificationRequested?.Invoke(new UserNotice()
            {
                Type = type,
                ShowUntil = DateTime.UtcNow.AddSeconds(secondsVisible),
                Title = title,
                Description = description,
                Details = details,
                Tag = tag
            });
        }
        public static void Prompt(UserPrompt prompt)
        {
            PromptRequested?.Invoke(prompt);
        }

    }
}
