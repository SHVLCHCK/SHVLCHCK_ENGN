// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a <see cref="FoliageInstance"/> is.</summary>
internal enum FoliageKind
{
    CopiedMesh,
    Grass,
    Flag,
}

/// <summary>Many copies of a mesh, a meadow or a flag on a frame, as it was when the game drew it.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Index">Its place among those of its kind.</param>
/// <param name="Layer">Its draw layer.</param>
/// <param name="ThrowsShadow">Whether it throws a shadow.</param>
/// <param name="Light">How light falls on it.</param>
internal readonly record struct FoliageInstance(FoliageKind Kind, int Index, int Layer, bool ThrowsShadow, FoliageLightUniforms Light);

/// <param name="Mesh">What the game drew.</param>
/// <param name="Uniforms">What the shader needs.</param>
/// <param name="Reach">How far a copy with a scale of 1 can be from its place, also when it bends.</param>
internal readonly record struct CopiedMeshInstance(CopiedMesh Mesh, CopiesUniforms Uniforms, float Reach);

/// <param name="Field">Where the blades stand.</param>
/// <param name="Uniforms">What the shader needs.</param>
internal readonly record struct GrassInstance(GrassField Field, GrassUniforms Uniforms);

/// <param name="Texture">The picture on the flag.</param>
/// <param name="Uniforms">What the shader needs.</param>
internal readonly record struct FlagInstance(Texture Texture, FlagUniforms Uniforms)
{
    public Vector3 Position => Uniforms.Position;

    public float Reach => Uniforms.Length + Uniforms.Height;
}

/// <summary>Everything of a frame that moves in the wind or is drawn many times. A frame without any never makes one.</summary>
internal sealed class FoliageList
{
    private readonly List<FoliageInstance> items = [];
    private readonly List<CopiedMeshInstance> copiedMeshes = [];
    private readonly List<GrassInstance> grasses = [];
    private readonly List<FlagInstance> flags = [];

    public ReadOnlySpan<FoliageInstance> Items => CollectionsMarshal.AsSpan(items);

    public ReadOnlySpan<CopiedMeshInstance> CopiedMeshes => CollectionsMarshal.AsSpan(copiedMeshes);

    public ReadOnlySpan<GrassInstance> Grasses => CollectionsMarshal.AsSpan(grasses);

    public ReadOnlySpan<FlagInstance> Flags => CollectionsMarshal.AsSpan(flags);

    public void Add(in CopiedMesh mesh, in WindPose wind)
    {
        CopiesUniforms uniforms = CopiesUniforms.From(mesh, wind);
        FoliageLightUniforms light = new() { HasLight = mesh.IsLit ? 1f : 0f, LightFromBehind = mesh.LightFromBehind };
        items.Add(new FoliageInstance(FoliageKind.CopiedMesh, copiedMeshes.Count, mesh.Layer, mesh.ThrowsShadow && mesh.IsLit, light));
        copiedMeshes.Add(new CopiedMeshInstance(mesh, uniforms, mesh.Mesh.Reach + uniforms.SwayFlutter));
    }

    public void Add(in Grass grass, in WindPose wind, ReadOnlySpan<GrassPush> pushes)
    {
        FoliageLightUniforms light = new() { HasLight = 1f, LightFromBehind = GrassLook.LightFromBehind };
        items.Add(new FoliageInstance(FoliageKind.Grass, grasses.Count, grass.Layer, grass.ThrowsShadow, light));
        grasses.Add(new GrassInstance(grass.Field, GrassUniforms.From(grass.Look, wind, pushes)));
    }

    public void Add(in Flag flag, in WindPose wind)
    {
        FoliageLightUniforms light = new() { HasLight = flag.IsLit ? 1f : 0f, LightFromBehind = flag.LightFromBehind, ShowsBothSides = 1f };
        items.Add(new FoliageInstance(FoliageKind.Flag, flags.Count, flag.Layer, flag.ThrowsShadow && flag.IsLit, light));
        flags.Add(new FlagInstance(flag.Texture, FlagUniforms.From(flag, wind)));
    }

    /// <summary>Whether something in the list shows a texture.</summary>
    public bool Uses(Texture texture)
    {
        foreach (ref readonly CopiedMeshInstance mesh in CopiedMeshes)
        {
            if (mesh.Mesh.Texture == texture)
            {
                return true;
            }
        }

        foreach (ref readonly FlagInstance flag in Flags)
        {
            if (flag.Texture == texture)
            {
                return true;
            }
        }

        return false;
    }

    public void Clear()
    {
        items.Clear();
        copiedMeshes.Clear();
        grasses.Clear();
        flags.Clear();
    }
}
