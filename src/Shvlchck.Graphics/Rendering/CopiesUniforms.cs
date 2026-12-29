// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What all copies of a mesh share, for CopiedMesh.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CopiesUniforms
{
    public WindUniforms Wind;

    /// <summary>How high a copy with a scale of 1 is, or 0 for stiff ones.</summary>
    public float SwayHeight;

    /// <summary>How far its top leans in a strong wind, in radians.</summary>
    public float SwayBend;
    public float SwayFlutter;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;

    public static CopiesUniforms From(in CopiedMesh mesh, in WindPose wind)
    {
        CopiesUniforms uniforms = new() { Wind = wind.Uniforms };

        if (mesh.Sway is Sway sway)
        {
            uniforms.SwayHeight = sway.Height;
            uniforms.SwayBend = float.DegreesToRadians(sway.Bend);
            uniforms.SwayFlutter = sway.Flutter;
        }

        return uniforms;
    }
}
