// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>A road and everything beside it, ready for the physics and the picture. <see cref="RoadBuilder.Build"/> makes it.</summary>
public sealed class Land
{
    private readonly RoadStretches stretches;

    /// <param name="line">The middle line of the road.</param>
    /// <param name="stretches">What is different on some parts of the road.</param>
    /// <param name="strip">The road with its two edges.</param>
    /// <param name="fields">The ground beside the road.</param>
    /// <param name="outline">The corners along the outside of the ground, counterclockwise.</param>
    internal Land(
        RoadLine line, RoadStretches stretches, RoadStrip strip, IReadOnlyList<LandTriangle> fields, IReadOnlyList<Vector3> outline)
    {
        this.stretches = stretches;
        Line = line;
        Strip = strip;
        Fields = fields;
        Outline = outline;
        Ground = [.. strip.CreateTriangles(), .. fields];
        LowestHeight = Ground.Min(triangle => MathF.Min(triangle.First.Y, MathF.Min(triangle.Second.Y, triangle.Third.Y)));
    }

    /// <summary>Gets the middle line of the road, for places and distances along it.</summary>
    public RoadLine Line { get; }

    /// <summary>Gets the road with its two edges, row by row, for a picture of it with lines or patches.</summary>
    public RoadStrip Strip { get; }

    /// <summary>Gets the ground beside the road.</summary>
    public IReadOnlyList<LandTriangle> Fields { get; }

    /// <summary>Gets the walls beside the road.</summary>
    public required IReadOnlyList<LandTriangle> RoadWalls { get; init; }

    /// <summary>Gets the buildings, in the order of the plan.</summary>
    public required IReadOnlyList<StandingBuilding> Buildings { get; init; }

    /// <summary>Gets the fence around the land.</summary>
    public required IReadOnlyList<LandTriangle> Fence { get; init; }

    /// <summary>Gets the corners along the outside of the ground, counterclockwise, seen from above.</summary>
    public IReadOnlyList<Vector3> Outline { get; }

    /// <summary>Gets the road, its edges and the ground. Together they have no hole.</summary>
    public IReadOnlyList<LandTriangle> Ground { get; }

    /// <summary>Gets the walls beside the road, the buildings and the fence around the land.</summary>
    public IReadOnlyList<LandTriangle> Walls =>
        field ??= [.. RoadWalls, .. Buildings.SelectMany(building => building.Triangles), .. Fence];

    /// <summary>Gets the height of the lowest ground. What is far below it has fallen out of the world.</summary>
    public float LowestHeight { get; }

    /// <summary>Finds how far along the road a point of the plan is, for example for the start line.</summary>
    /// <param name="pointName">The name of the point.</param>
    /// <exception cref="ArgumentException">Thrown when the plan has no point with this name.</exception>
    public float GetDistanceOf(string pointName)
    {
        return stretches.GetDistanceOf(pointName);
    }

    /// <summary>Finds what the road is made of at a place.</summary>
    /// <param name="distance">How far the place is along the road.</param>
    /// <returns>The name of the surface.</returns>
    public string GetSurfaceAt(float distance)
    {
        return stretches.GetSurfaceAt(distance);
    }
}
