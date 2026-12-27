// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>Builds a road and the land beside it from a plan without mistakes.</summary>
internal static class LandBuilder
{
    /// <summary>Builds everything.</summary>
    /// <param name="plan">The plan. <see cref="RoadChecks"/> has found no mistake in it.</param>
    /// <param name="settings">How to build it.</param>
    /// <exception cref="InvalidOperationException">Thrown when the ground would have a hole.</exception>
    public static Land Build(RoadPlan plan, RoadBuildSettings settings)
    {
        RoadLine line = new(plan.Points, settings.PieceLength);
        RoadStrip strip = new(plan, line, settings.EdgeWidth);
        GroundHeights heights = new(line, plan.Hills ?? [], settings.EdgeWidth, settings.HillDistance);
        LandRectangle rectangle = LandRectangle.Around(line, settings.LandMargin + settings.EdgeWidth, settings.FieldSize);
        GroundBuilder groundBuilder = new(strip, heights, rectangle, settings.FieldSize);
        IReadOnlyList<Vector3> outline = groundBuilder.GetOutline();
        IReadOnlyList<LandTriangle> ground = [.. strip.CreateTriangles(), .. groundBuilder.CreateTriangles(plan.GroundSurface)];
        ThrowIfThereIsAHole(ground, outline);

        WallBuilder walls = new(settings);
        AddRoadWalls(walls, new RoadStretches(plan, line), strip, line);
        AddBuildings(walls, plan.Buildings ?? [], heights, settings);
        walls.AddFence(outline);
        return new Land(line, ground, walls.Triangles, ground.Min(GetLowestHeight));
    }

    private static void AddRoadWalls(WallBuilder walls, RoadStretches stretches, RoadStrip strip, RoadLine line)
    {
        foreach (bool isLeft in new[] { true, false })
        {
            foreach ((int first, int pieces) in stretches.GetWalls(isLeft))
            {
                walls.AddRoadWall(strip, line, first, pieces, isLeft);
            }
        }
    }

    private static void AddBuildings(
        WallBuilder walls, IReadOnlyList<Building> buildings, GroundHeights heights, RoadBuildSettings settings)
    {
        foreach (Building building in buildings)
        {
            IReadOnlyList<ExactPoint> corners = Outline.Prepare(building.Outline);
            double[] groundHeights = [.. GetPlacesAlong(corners, settings.FieldSize).Select(heights.GetHeight)];
            float bottom = (float)groundHeights.Min() - settings.WallDepth;
            walls.AddBuilding(corners, bottom, (float)groundHeights.Max() + building.Height, building.Surface);
        }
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
            throw new InvalidOperationException(FormattableString.Invariant(
                $"The ground has a hole near x {holes[0].X:0} and z {holes[0].Z:0}. Use shorter pieces of road or larger fields."));
        }
    }

    private static float GetLowestHeight(LandTriangle triangle)
    {
        return MathF.Min(triangle.First.Y, MathF.Min(triangle.Second.Y, triangle.Third.Y));
    }
}
