// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One copy of a mesh for CopiedMesh.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct GpuMeshCopy
{
    public Vector3 Position;
    public Quaternion Rotation;
    public Vector3 Scale;
    public PackedColor Tint;

    public static GpuMeshCopy From(in MeshCopy copy)
    {
        return new GpuMeshCopy
        {
            Position = copy.Position,
            Rotation = Quaternion.Normalize(copy.Rotation),
            Scale = copy.Scale,
            Tint = PackedColor.From(copy.Tint with { Alpha = 1f }),
        };
    }
}
