// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where a flat and level mesh is, before it has a place in the world.</summary>
/// <param name="Low">Its smallest X and Z.</param>
/// <param name="High">Its largest X and Z.</param>
/// <param name="Height">Its Y, which is the same everywhere.</param>
internal readonly record struct LevelArea(Vector2 Low, Vector2 High, float Height)
{
    /// <summary>How much the corners can differ, as a part of the size. A game may have rounded them.</summary>
    private const float Tolerance = 0.0001f;

    /// <summary>Gives the area of a shape, or null when it is not flat and level.</summary>
    public static LevelArea? Find(MeshData data)
    {
        Vector3 low = new(float.PositiveInfinity);
        Vector3 high = new(float.NegativeInfinity);

        foreach (ref readonly MeshVertex vertex in data.Vertices)
        {
            low = Vector3.Min(low, vertex.Position);
            high = Vector3.Max(high, vertex.Position);
        }

        Vector3 size = high - low;

        return size.Y <= MathF.Max(size.X, size.Z) * Tolerance
            ? new LevelArea(new Vector2(low.X, low.Z), new Vector2(high.X, high.Z), (low.Y + high.Y) / 2f)
            : null;
    }

    /// <summary>Gives the same area after the mesh was moved.</summary>
    public LevelArea Move(Vector3 way)
    {
        Vector2 aside = new(way.X, way.Z);
        return new LevelArea(Low + aside, High + aside, Height + way.Y);
    }

    /// <summary>Whether a place is straight above or below the area.</summary>
    public bool IsAboveOrBelow(Vector3 place)
    {
        return place.X >= Low.X && place.X <= High.X && place.Z >= Low.Y && place.Z <= High.Y;
    }
}
