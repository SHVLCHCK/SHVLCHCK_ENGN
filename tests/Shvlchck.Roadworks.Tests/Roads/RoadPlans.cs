// 261227_code
// 261227_documentation
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Roadworks.Tests.Roads;

/// <summary>Small roads for the tests.</summary>
internal static class RoadPlans
{
    public static RoadBuildSettings Settings { get; } = new()
    {
        PieceLength = 2f,
        EdgeWidth = 1f,
        LeastInnerRadius = 3f,
        LeastGap = 5f,
        SteepestSlope = 0.2f,
        WallHeight = 1f,
        WallThickness = 0.5f,
        WallSurface = "stone",
        WallDepth = 2f,
        FieldSize = 8f,
        LandMargin = 30f,
        HillDistance = 20f,
        FenceHeight = 2f,
        FenceSurface = "stone",
    };

    public static IReadOnlyCollection<string> SurfaceNames { get; } = ["tar", "line", "grass", "stone", "sand"];

    /// <summary>200 meters wide and 100 meters long, clockwise from the near left corner, with a radius of 20 at each corner.</summary>
    public static RoadPlan Rectangle { get; } = new()
    {
        Surface = "tar",
        EdgeSurface = "line",
        GroundSurface = "grass",
        Points = [Point("a", 0f, 0f), Point("b", 0f, -100f), Point("c", 200f, -100f), Point("d", 200f, 0f)],
    };

    public static RoadPoint Point(string? name, float x, float z, float? radius = 20f, float height = 0f, float width = 10f)
    {
        return new RoadPoint { Name = name, X = x, Z = z, Height = height, Width = width, Radius = radius };
    }

    public static Building CreateBuilding(params (float X, float Z)[] corners)
    {
        return new Building
        {
            Height = 6f,
            Surface = "stone",
            Outline = [.. corners.Select(corner => new OutlineCorner { X = corner.X, Z = corner.Z })],
        };
    }
}
