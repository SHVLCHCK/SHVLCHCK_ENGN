// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A triangle of a road or of the land beside it. Its corners run counterclockwise, seen from its front.</summary>
/// <param name="Surface">The name of the surface that it is made of.</param>
/// <param name="IsDark">Whether it is in a dark band. The edges of a road and its walls have them.</param>
internal readonly record struct LandTriangle(Vector3 First, Vector3 Second, Vector3 Third, string Surface, bool IsDark);

/// <summary>A building as it stands on the land.</summary>
/// <param name="Surface">The name of the surface that it is made of.</param>
/// <param name="Corners">Its corners counterclockwise, seen from above.</param>
/// <param name="Bottom">The height at which its walls begin, below the ground.</param>
/// <param name="Ground">The height of the highest ground beside it.</param>
/// <param name="Top">The height of its flat roof.</param>
/// <param name="Triangles">Its walls and its roof.</param>
internal sealed record StandingBuilding(
    string Surface, IReadOnlyList<ExactPoint> Corners, float Bottom, float Ground, float Top, IReadOnlyList<LandTriangle> Triangles);

/// <summary>A road and everything beside it, ready for the physics and the picture.</summary>
/// <param name="Line">The middle line of the road.</param>
/// <param name="Strip">The road with its two edges.</param>
/// <param name="Fields">The ground beside the road.</param>
/// <param name="RoadWalls">The walls beside the road.</param>
/// <param name="Buildings">The buildings.</param>
/// <param name="Fence">The fence around the land.</param>
/// <param name="Outline">The corners along the outside of the ground, counterclockwise.</param>
internal sealed record Land(
    RoadLine Line,
    RoadStrip Strip,
    IReadOnlyList<LandTriangle> Fields,
    IReadOnlyList<LandTriangle> RoadWalls,
    IReadOnlyList<StandingBuilding> Buildings,
    IReadOnlyList<LandTriangle> Fence,
    IReadOnlyList<Vector3> Outline)
{
    /// <summary>The road, its edges and the ground. Together they have no hole.</summary>
    public IReadOnlyList<LandTriangle> Ground { get; } = [.. Strip.CreateTriangles(), .. Fields];

    /// <summary>The walls beside the road, the buildings and the fence around the land.</summary>
    public IReadOnlyList<LandTriangle> Walls { get; } =
        [.. RoadWalls, .. Buildings.SelectMany(building => building.Triangles), .. Fence];

    /// <summary>The height of the lowest ground.</summary>
    public float LowestHeight => Ground.Min(triangle => MathF.Min(triangle.First.Y, MathF.Min(triangle.Second.Y, triangle.Third.Y)));
}
