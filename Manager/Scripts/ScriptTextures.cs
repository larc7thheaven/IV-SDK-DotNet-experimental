using System;
using System.Collections.Generic;
using System.Linq;

using IVSDKDotNet;
using IVSDKDotNet.Internal;

using Manager.Plugins;
using Manager.Tasks;

namespace Manager.Scripts
{
    /// <summary>
    /// Knows which script created which Direct3D9 texture, and releases the textures of scripts that ended.
    /// </summary>
    internal static class ScriptTextures
    {
        private static readonly List<IntPtr> unownedTextures = new List<IntPtr>();

        /// <summary>Registers a Direct3D9 texture for the script <paramref name="forScript"/>, which releases it when it is aborted.</summary>
        public static void Register(string forScript, IntPtr ptr)
        {
            // The wrapper passes the name of the assembly, which stays the same when the file is renamed
            FoundScript fs = ScriptManager.GetActiveScriptsSnapshot().LastOrDefault(x => ManagerAccess.GetOwnerName(x.ScriptAssembly) == forScript)
                ?? ScriptManager.GetFoundScript(forScript);

            // Direct3D reuses the addresses of released textures: an entry of an earlier texture would release this new one
            lock (unownedTextures)
                unownedTextures.Remove(ptr);
            foreach (FoundScript other in ScriptManager.GetActiveScriptsSnapshot())
            {
                if (other != fs)
                    other.RemoveTexture(ptr);
            }

            // A plugin keeps running when the scripts are reloaded, and so do its textures
            if (fs == null && PluginManager.GetActivePluginsSnapshot().Any(x => ManagerAccess.GetOwnerName(x.TheAssembly) == forScript))
                return;

            if (fs == null)
            {
                Logger.LogDebug("Could not find script to assign texture to! Adding to global texture list.");
                lock (unownedTextures)
                    unownedTextures.Add(ptr);
                return;
            }

            if (!fs.AddTexture(ptr))
            {
                Logger.LogDebugEx("Texture {0} is already registered for script {1}.", ptr, fs.GetEntryPointName());
                return;
            }

            Logger.LogDebugEx("Registered texture {0} for script {1}.", ptr, fs.GetEntryPointName());
        }
        /// <summary>Releases the textures that could not be assigned to any script.</summary>
        public static void ReleaseUnowned()
        {
            IntPtr[] textures;
            lock (unownedTextures)
            {
                textures = unownedTextures.ToArray();
                unownedTextures.Clear();
            }

            ReleaseLater(textures, "no particular script");
        }

        /// <summary>
        /// Releases the textures a moment later on the render thread. A script can be aborted from the UI, in the middle of a frame
        /// in which it already drew: ImGui still uses its textures at the end of that frame.
        /// </summary>
        public static void ReleaseLater(IntPtr[] textures, string owner)
        {
            if (textures.Length == 0)
                return;

            DelayedActionManager.StartDelayedAction(
                string.Format("Releasing {0} texture(s) of {1}.", textures.Length, owner),
                DateTime.UtcNow.AddSeconds(1),
                () => Release(textures));
        }

        private static void Release(IntPtr[] textures)
        {
            foreach (IntPtr texture in textures)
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
