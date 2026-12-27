// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>A building as it stands on the land.</summary>
public sealed class StandingBuilding
{
    private readonly IReadOnlyList<ExactPoint> corners;

    /// <param name="surface">The name of the surface that it is made of.</param>
    /// <param name="corners">Its corners counterclockwise, seen from above.</param>
    /// <param name="bottom">The height at which its walls begin.</param>
    /// <param name="ground">The height of the highest ground beside it.</param>
    /// <param name="top">The height of its roof.</param>
    /// <param name="triangles">Its walls and its roof.</param>
    internal StandingBuilding(
        string surface, IReadOnlyList<ExactPoint> corners, float bottom, float ground, float top, IReadOnlyList<LandTriangle> triangles)
    {
        this.corners = corners;
        Surface = surface;
        Bottom = bottom;
        Ground = ground;
        Top = top;
        Triangles = triangles;
        Corners = [.. corners.Select(corner => corner.ToFlat()).Select(corner => new Vector2((float)corner.X, (float)corner.Z))];
    }

    /// <summary>Gets the name of the surface that it is made of.</summary>
    public string Surface { get; }

    /// <summary>
    /// Gets its corners counterclockwise, seen from above. X goes to the right, and Y is the Z of the world, so it goes to the near side.
    /// </summary>
    public IReadOnlyList<Vector2> Corners { get; }

    /// <summary>Gets the height at which its walls begin, below the ground.</summary>
    public float Bottom { get; }

    /// <summary>Gets the height of the highest ground beside it.</summary>
    public float Ground { get; }

    /// <summary>Gets the height of its flat roof.</summary>
    public float Top { get; }

    /// <summary>Gets its walls and its roof.</summary>
    public IReadOnlyList<LandTriangle> Triangles { get; }

    /// <summary>Says whether a place is inside of the building, seen from above.</summary>
    /// <param name="place">The place. X goes to the right, and Y is the Z of the world.</param>
    public bool Contains(Vector2 place)
    {
        return Outline.GetDistance(corners, new FlatVector(place.X, place.Y)) <= 0.0;
    }
}
