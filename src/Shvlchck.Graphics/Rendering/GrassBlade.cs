// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One blade of grass for Grass.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct GrassBlade
{
    /// <summary>Where its root is.</summary>
    public Vector3 Position;

    /// <summary>Four chances: where it leans to, how short it is, how far it leans, and how soon it is dry.</summary>
    public PackedColor Chances;

    /// <summary>The direction of the ground, from 0 to 1 for each part, and then its place in the order in which blades go in the distance.</summary>
    public PackedColor GroundAndOrder;
}
