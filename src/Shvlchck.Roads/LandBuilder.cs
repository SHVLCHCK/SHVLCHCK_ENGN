// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>Builds a road and the land beside it from a plan without mistakes.</summary>
internal static class LandBuilder
{
    /// <summary>Builds everything.</summary>
    /// <param name="plan">The plan. <see cref="RoadChecks"/> has found no mistake in it.</param>
    /// <param name="settings">How to build it.</param>
    /// <exception cref="ShvlchckException">Thrown when the ground would have a hole.</exception>
    public static Land Build(RoadPlan plan, RoadBuildSettings settings)
    {
        RoadLine line = new(plan.Points, settings.PieceLength);
        RoadStrip strip = new(plan, line, settings.EdgeWidth);
        GroundHeights heights = new(line, plan.Hills ?? [], settings.EdgeWidth, settings.HillDistance);
        LandRectangle rectangle = LandRectangle.Around(line, settings.LandMargin + settings.EdgeWidth, settings.FieldSize);
        GroundBuilder groundBuilder = new(strip, heights, rectangle, settings.FieldSize);
        IReadOnlyList<Vector3> outline = groundBuilder.GetOutline();
        WallBuilder walls = new(settings);
        RoadStretches stretches = new(plan, line);
        Land land = new(line, stretches, strip, groundBuilder.CreateTriangles(plan.GroundSurface), outline)
        {
            RoadWalls = BuildRoadWalls(walls, stretches, strip, line),
            Buildings = [.. (plan.Buildings ?? []).Select(building => Build(building, walls, heights, settings))],
            Fence = walls.BuildFence(outline),
        };
        ThrowIfThereIsAHole(land.Ground, outline);
        return land;
    }

    private static List<LandTriangle> BuildRoadWalls(WallBuilder walls, RoadStretches stretches, RoadStrip strip, RoadLine line)
    {
        List<LandTriangle> triangles = [];

        foreach (bool isLeft in new[] { true, false })
        {
            foreach ((int first, int pieces) in stretches.GetWalls(isLeft))
            {
                triangles.AddRange(walls.BuildRoadWall(strip, line, first, pieces, isLeft));
            }
        }

        return triangles;
    }

    private static StandingBuilding Build(RoadBuilding building, WallBuilder walls, GroundHeights heights, RoadBuildSettings settings)
    {
        IReadOnlyList<ExactPoint> corners = Outline.Prepare(building.Outline);
        double[] groundHeights = [.. GetPlacesAlong(corners, settings.FieldSize).Select(heights.GetHeight)];
        float bottom = (float)groundHeights.Min() - settings.WallDepth;
        float ground = (float)groundHeights.Max();
        float top = ground + building.Height;
        return new StandingBuilding(
            building.Surface, corners, bottom, ground, top, walls.BuildBuilding(corners, bottom, top, building.Surface));
    }

    /// <summary>Places along the sides of an outline that are at most a field apart.</summary>
    private static IEnumerable<FlatVector> GetPlacesAlong(IReadOnlyList<ExactPoint> corners, float fieldSize)
    {
        for (int index = 0; index < corners.Count; index++)
        {
            FlatVector start = corners[index].ToFlat();
            FlatVector side = corners[(index + 1) % corners.Count].ToFlat() - start;
            int parts = (int)Math.Ceiling(side.Length / fieldSize);

            for (int part = 0; part < parts; part++)
            {
                yield return start + (side * ((double)part / parts));
            }
        }
    }

    /// <summary>The checks of the plan rule out a hole. This makes sure that no car ever falls through one that they missed.</summary>
    private static void ThrowIfThereIsAHole(IReadOnlyList<LandTriangle> ground, IReadOnlyList<Vector3> outline)
    {
        IReadOnlyList<Vector3> holes = HoleFinder.FindHoles(ground, outline);

        if (holes.Count > 0)
        {
            throw new ShvlchckException(RoadErrorCodes.WrongRoad, FormattableString.Invariant(
                $"The ground has a hole near x {holes[0].X:0} and z {holes[0].Z:0}. Use shorter pieces of road or larger fields."));
        }
    }
}
