// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What turns a depth into a distance, for Distance.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct DistanceUniforms
{
    public float NearestDistance;
    public float FlatReach;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector2 Unused;

    public static DistanceUniforms From(in CameraPose camera)
    {
        return new DistanceUniforms { NearestDistance = camera.NearestDistance, FlatReach = camera.FlatReachInUnits };
    }
}
