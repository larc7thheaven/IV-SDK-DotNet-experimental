using System;
using System.Drawing;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

namespace TestScript
{
    static class LightHelper
    {
        public static void DrawLightCone(Vector3 source, Vector3 direction, Color color, float intensity, float range, float innerConeAngleMaybe, float volConeAngle, float volIntensity, float volScale, int txdSlot, int txdHash, int interior, uint ptr)
        {
            Vector3 tanDir = -Vector3.UnitZ;

            // 0x500 = ?
            // 0x4 = Cast Shadow
            // 0x8 = Draw Volume

            // If you set
            // TXD Slot: 2152
            // TEX Hash: 1382732640
            // this will apply the disco ball texture you can see in the strip club to the light

            // txdSlot
            // txdHash

            eLightFlags newFlags = eLightFlags.Vehicle | eLightFlags.DrawVolume | eLightFlags.InteriorOnly | eLightFlags.ExteriorOnly;
            IVShadows.AddSceneLight(0, (uint)eLightType.Spot, (uint)newFlags, direction, tanDir, source, color, intensity, txdSlot, txdHash, range, innerConeAngleMaybe, volConeAngle, volIntensity, volScale, interior, 0, ptr);
        }

    }
}
