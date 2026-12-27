// 261227_code
// 261227_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The colors of a sky for Sky.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SkyUniforms
{
    public Vector4 TopColor;
    public Vector4 HorizonColor;
    public Vector4 GroundColor;
    public float HalvingsPerDegree;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector3 Unused;

    public static SkyUniforms From(in SkyPose sky)
    {
        return new SkyUniforms
        {
            TopColor = GetSolid(sky.TopColor),
            HorizonColor = GetSolid(sky.HorizonColor),
            GroundColor = GetSolid(sky.GroundColor),
            HalvingsPerDegree = 1f / sky.HorizonDegrees,
        };
    }

    private static Vector4 GetSolid(Color color)
    {
        return new Vector4(color.Red, color.Green, color.Blue, 1f);
    }
}
