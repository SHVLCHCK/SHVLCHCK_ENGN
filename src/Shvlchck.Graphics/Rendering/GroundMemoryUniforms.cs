// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where the pictures of a <see cref="GroundMemory"/> lie in the world, for GroundMemory.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct GroundMemoryUniforms
{
    /// <summary>The X and Z around which it remembers.</summary>
    public Vector2 Middle;
    public float Reach;

    /// <summary>How much of a picture one unit of the world is.</summary>
    public float PicturesPerUnit;
    public float CellSize;
    public float MostDepth;

    /// <summary>1 for a mesh on which only the snow shows marks.</summary>
    public float IsOnlyInSnow;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;

    public static GroundMemoryUniforms From(GroundMemory memory)
    {
        return new GroundMemoryUniforms
        {
            Middle = memory.Middle,
            Reach = memory.Reach,
            PicturesPerUnit = 1f / memory.Width,
            CellSize = memory.CellSize,
            MostDepth = memory.MostDepth,
        };
    }

    /// <summary>Gives the same for one mesh.</summary>
    public readonly GroundMemoryUniforms For(in MeshInstance mesh)
    {
        return this with { IsOnlyInSnow = mesh.Marks == GroundMarks.InSnow ? 1f : 0f };
    }
}

/// <summary>What materials need to know on ground with marks: how it is seen, and where the marks are.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MarkedViewUniforms
{
    public MaterialViewUniforms View;
    public GroundMemoryUniforms Memory;
}

/// <summary>The same in a wet or white world.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MarkedWeatheredViewUniforms
{
    public WeatheredViewUniforms View;
    public GroundMemoryUniforms Memory;
}

/// <summary>What the blades of a meadow need to know when something trod them down.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct TroddenGrassUniforms
{
    public GrassUniforms Grass;
    public GroundMemoryUniforms Memory;
}

/// <summary>What fog needs to know when somebody walked through it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct StirredAirUniforms
{
    public AirUniforms Air;
    public GroundMemoryUniforms Memory;
}
