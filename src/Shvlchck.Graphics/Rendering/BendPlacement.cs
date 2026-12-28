// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where something bends the picture, for Bend.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BendPlacement
{
    public Vector3 Center;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;
    public Vector2 HalfSize;
    public Vector2 UnusedToo;

    public static BendPlacement From(in Bend bend)
    {
        return new BendPlacement { Center = bend.Position, HalfSize = bend.Size / 2f };
    }
}
