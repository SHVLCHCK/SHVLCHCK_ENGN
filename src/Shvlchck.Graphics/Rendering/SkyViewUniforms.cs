// 261227_code
// 261227_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Which way the viewer looks at each place of the picture, for Sky.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SkyViewUniforms
{
    public Vector4 Middle;

    /// <summary>What the direction gains from the middle to the right edge of the picture.</summary>
    public Vector4 ToRightEdge;

    /// <summary>What the direction gains from the middle to the top edge of the picture.</summary>
    public Vector4 ToTopEdge;

    public static SkyViewUniforms From(in CameraPose camera, float aspectRatio)
    {
        (Vector3 toRightEdge, Vector3 toTopEdge) = camera.GetWaysToEdges(aspectRatio);

        return new SkyViewUniforms
        {
            Middle = new Vector4(camera.Forward, 0f),
            ToRightEdge = new Vector4(toRightEdge, 0f),
            ToTopEdge = new Vector4(toTopEdge, 0f),
        };
    }
}
