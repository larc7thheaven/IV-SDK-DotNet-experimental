using System;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    public class UserNoticesTests
    {
        [Fact]
        public void Notify_RaisesTheEventWithAllFields()
        {
            UserNotice seen = null;
            Action<UserNotice> handler = n => seen = n;
            UserNotices.NotificationRequested += handler;
            try
            {
                DateTime before = DateTime.UtcNow;
                UserNotices.Notify(NotificationType.Warning, 5d, "title", "desc", "tag", "details");

                Assert.NotNull(seen);
                Assert.Equal(NotificationType.Warning, seen.Type);
                Assert.Equal("title", seen.Title);
                Assert.Equal("desc", seen.Description);
                Assert.Equal("tag", seen.Tag);
                Assert.Equal("details", seen.Details);
                Assert.InRange(seen.ShowUntil, before.AddSeconds(5d), DateTime.UtcNow.AddSeconds(5d));
            }
            finally
            {
                UserNotices.NotificationRequested -= handler;
            }
        }

        [Fact]
        public void NotifyAndPrompt_WithoutSubscribers_DoNotThrow()
        {
            UserNotices.Notify(NotificationType.Info, 1d, "t", "d", null);
            UserNotices.Prompt(new UserPrompt());
        }

        [Fact]
        public void Prompt_ForwardsTheSameInstance()
        {
            UserPrompt prompt = new UserPrompt()
            {
                Title = "t",
                Text = "text",
                Size = new System.Numerics.Vector2(300f, 100f),
                AlternativeText = "No",
                OnConfirm = () => { },
                OnAlternative = () => { }
            };
            UserPrompt seen = null;
            Action<UserPrompt> handler = p => seen = p;
            UserNotices.PromptRequested += handler;
            try
            {
                UserNotices.Prompt(prompt);
                Assert.Same(prompt, seen);
                Assert.Equal("OK", seen.ConfirmText);
            }
            finally
            {
                UserNotices.PromptRequested -= handler;
            }
        }
    }
}
