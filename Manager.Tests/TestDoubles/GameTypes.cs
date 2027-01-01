using System;
using System.Collections.Generic;

// The few wrapper types FoundScript mentions. Only what the linked Manager sources use.
namespace IVSDKDotNet
{
    public class Script
    {
    }

    public struct ImGuiIV_DrawingContext
    {
    }

    public static class Helper
    {
        public static string CleanPhoneNumber(string number) => number.Replace(" ", string.Empty).Replace("-", string.Empty);
    }

    /// <summary>Textures with a reference count, like Direct3D9 has.</summary>
    public static class ImGuiIV
    {
        public static readonly Dictionary<IntPtr, int> TextureReferences = new Dictionary<IntPtr, int>();

        public static bool IsTextureValid(IntPtr texture) => TextureReferences.TryGetValue(texture, out int references) && references > 0;
        public static bool ReleaseTexture(ref IntPtr texture)
        {
            TextureReferences[texture]--;
            texture = IntPtr.Zero;
            return true;
        }
    }
}
