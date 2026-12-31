using System;

using IVSDKDotNet;

using Manager.Classes.Tasks;
using Manager.Managers;

namespace Manager.Classes
{
    /// <summary>
    /// Releases the Direct3D9 textures of scripts that ended.
    /// </summary>
    internal static class TextureCleanup
    {
        /// <summary>
        /// Releases the textures a moment later on the render thread. A script can be aborted from the UI, in the middle of a frame
        /// in which it already drew: ImGui still uses its textures at the end of that frame.
        /// </summary>
        public static void ReleaseLater(IntPtr[] textures, string owner)
        {
            if (textures.Length == 0)
                return;

            DelayedActionManager.StartDelayedAction(
                Guid.NewGuid(),
                string.Format("Releasing {0} texture(s) of {1}.", textures.Length, owner),
                DateTime.UtcNow.AddSeconds(1),
                Release,
                textures);
        }

        private static void Release(DelayedAction action, object parameter)
        {
            foreach (IntPtr texture in (IntPtr[])parameter)
            {
                // One reference is the script's own, which it may have released already, and one was held for the manager
                while (ImGuiIV.IsTextureValid(texture))
                {
                    IntPtr ptr = texture; // ReleaseTexture sets it to zero
                    if (!ImGuiIV.ReleaseTexture(ref ptr))
                        break;
                }
            }
        }
    }
}
