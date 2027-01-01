using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Managers;

namespace Manager.UI.ImGuiHelpers
{
    /// <summary>Draws a <see cref="UserPrompt"/> in the middle of the screen.</summary>
    internal sealed class ImPopup
    {

        private readonly UserPrompt prompt;
        private readonly string description;

        public ImPopup(UserPrompt prompt)
        {
            this.prompt = prompt;
            description = ImText.ForFormatted(prompt.Text); // drawn with ImGuiIV.Text
        }

        public void Open()
        {
            ImGuiIV.OpenPopup(prompt.Title);
        }

        /// <returns>False once the popup is closed and can be removed.</returns>
        public bool Show()
        {
            return ImGuiIV.CreateSimplePopupDialog(prompt.Title,
                description,
                prompt.Size,
                prompt.Size == Vector2.Zero ? eImGuiWindowFlags.AlwaysAutoResize : eImGuiWindowFlags.None,
                true,
                prompt.ConfirmText != null,
                prompt.AlternativeText != null,
                prompt.ConfirmText,
                prompt.AlternativeText,
                prompt.OnConfirm,
                prompt.OnAlternative);
        }

    }
}
