// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>
/// What the material of one mesh was when the game drew it, for MaterialNumbers.hlsli. The fields are in the same order there. All colors are
/// on the linear scale.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MaterialUniforms
{
    /// <summary>How much more than air glass slows light down for a <see cref="Material.Bending"/> of 1.</summary>
    private const float SlowingOfGlass = 0.5f;

    public Vector3 Color;
    public float Roughness;
    public Vector3 PatternColor;
    public float Metalness;

    /// <summary>The light that the thing gives off, or that only its cracks do.</summary>
    public Vector3 Glow;
    public float Coat;

    /// <summary>These three turn a place in the world into one in the pattern, where 1 is the size of the pattern.</summary>
    public Vector4 ToPatternX;
    public Vector4 ToPatternY;
    public Vector4 ToPatternZ;
    public float Pattern;
    public float PatternStrength;
    public float PatternSize;
    public float Bumps;
    public float Wetness;
    public float Seconds;
    public float IsLit;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused1;
    public float Clearness;
    public float Thickness;

    /// <summary>How much slower light is in the glass than in air.</summary>
    public float Slowing;
    public float Unused2;

    /// <summary>Whether something can be seen through it.</summary>
    public readonly bool IsGlass => Clearness > 0f;

    /// <summary>Whether it gives off light. A mesh can also do that without its material.</summary>
    public readonly bool Shines => Glow != Vector3.Zero;

    /// <summary>Copies a material for one mesh.</summary>
    public static MaterialUniforms From(Material material, in MeshInstance mesh)
    {
        (Vector4 toPatternX, Vector4 toPatternY, Vector4 toPatternZ) = FindWaysToPattern(material, mesh);

        return new MaterialUniforms
        {
            Color = ColorScale.ToLinear(material.Color),
            Roughness = material.Roughness,
            PatternColor = ColorScale.ToLinear(material.PatternColor),
            Metalness = material.Metalness,
            Glow = ColorScale.ToLinear(material.GlowColor) * material.GlowStrength,
            Coat = material.Coat,
            ToPatternX = toPatternX,
            ToPatternY = toPatternY,
            ToPatternZ = toPatternZ,
            Pattern = (float)material.Pattern,
            PatternStrength = material.PatternStrength,
            PatternSize = material.PatternSize,
            Bumps = material.Bumps,
            Wetness = material.Wetness,
            Seconds = material.Seconds,
            IsLit = mesh.IsLit ? 1f : 0f,
            Clearness = material.Clearness,
            Thickness = material.Thickness,
            Slowing = 1f + (material.Bending * SlowingOfGlass),
        };
    }

    /// <summary>
    /// Each way is one direction of the pattern in the world, scaled so that the size of the pattern becomes 1. Its last part is where the
    /// pattern starts.
    /// </summary>
    private static (Vector4 X, Vector4 Y, Vector4 Z) FindWaysToPattern(Material material, in MeshInstance mesh)
    {
        Quaternion rotation = material.IsPatternInWorld ? Quaternion.Identity : Quaternion.Normalize(mesh.Rotation);
        Vector3 origin = material.IsPatternInWorld ? Vector3.Zero : mesh.Position;
        Vector3 offset = material.PatternOffset;

        return (
            CreateWay(Vector3.UnitX, offset.X),
            CreateWay(Vector3.UnitY, offset.Y),
            CreateWay(Vector3.UnitZ, offset.Z));

        Vector4 CreateWay(Vector3 axis, float start)
        {
            Vector3 direction = Vector3.Transform(axis, rotation);
            return new Vector4(direction, start - Vector3.Dot(direction, origin)) / material.PatternSize;
        }
    }
}
