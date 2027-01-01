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

            // TXD slot 2152 with texture hash 1382732640 gives the light the disco ball texture of the strip club

            eLightFlags flags = eLightFlags.Vehicle | eLightFlags.DrawVolume | eLightFlags.InteriorOnly | eLightFlags.ExteriorOnly;

            // Named, because neighbours have the same type: the AddSceneLight hook, for example, gives texHash before txdSlot
            IVShadows.AddSceneLight(
                a1: 0,
                lightType: eLightType.Spot,
                flags: flags,
                vDir: direction,
                vTanDir: tanDir,
                vPos: source,
                vColor: color,
                fIntensity: intensity,
                txdSlot: txdSlot,
                texHash: txdHash,
                fRange: range,
                fInnerConeAngle: innerConeAngleMaybe,
                fOuterConeAngle: volConeAngle,
                fVolIntensity: volIntensity,
                fVolSizeScale: volScale,
                interiorId: interior,
                a15: 0,
                nID: ptr);
        }

    }
}
