// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roads.Tests;

public sealed class LandTests
{
    /// <summary>A road with everything that a plan can have.</summary>
    private static readonly RoadPlan Plan = RoadPlans.Rectangle with
    {
        Points = [.. RoadPlans.Rectangle.Points.Select((point, index) => point with { Height = index * 2f })],
        Stretches =
        [
            new RoadStretch { From = "a", To = "b", LeftWall = true },
            new RoadStretch { From = "b", To = "c", RightWall = true, Surface = "sand" },
        ],
        Hills = [new GroundHill { X = 100f, Z = -50f, Radius = 40f, Height = 10f }],
        Buildings = [RoadPlans.CreateBuilding((40f, -70f), (60f, -70f), (60f, -60f), (50f, -60f), (50f, -40f), (40f, -40f))],
    };

    private static readonly Land Land = RoadBuilder.Build(Plan, RoadPlans.Settings);

    [Fact]
    public void TheGroundIsWholeAndFacesUp()
    {
        AssertIsWhole(Land);
    }

    [Fact]
    public void AMissingTriangleIsAHole()
    {
        LandTriangle[] ground = [.. Land.Ground];
        LandTriangle missing = ground[ground.Length / 2];

        IReadOnlyList<Vector3> holes = HoleFinder.FindHoles([.. ground.Where(triangle => triangle != missing)], GetOutline(Land));

        Assert.Equal(3, holes.Count);
        Assert.Contains((missing.First + missing.Second) / 2f, holes);
    }

    [Fact]
    public void TwoTrianglesOnTopOfEachOtherAreAMistakeToo()
    {
        Assert.NotEmpty(HoleFinder.FindHoles([.. Land.Ground, Land.Ground[10]], GetOutline(Land)));
    }

    /// <summary>A corner of a field between two far corners of the border would break the border. The game must say so.</summary>
    [Fact]
    public void SettingsThatMakeAHoleAreRefused()
    {
        RoadBuildSettings settings = RoadPlans.Settings with { PieceLength = 10f, FieldSize = 4f };

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => RoadBuilder.Build(Plan, settings));

        Assert.Equal("SHV13001", exception.Code);
        Assert.Contains("The ground has a hole near", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AStretchChangesTheRoadOnlyBetweenItsPoints()
    {
        RoadLine line = Land.Line;

        Assert.Equal("tar", Land.GetSurfaceAt(line.PointDistances[1] - 1f));
        Assert.Equal("sand", Land.GetSurfaceAt(line.PointDistances[1] + 1f));
        Assert.Equal("sand", Land.GetSurfaceAt(line.PointDistances[2] - 1f));
        Assert.Equal("tar", Land.GetSurfaceAt(line.PointDistances[2] + 1f));
        Assert.Contains(Land.Ground, triangle => triangle.Surface == "sand");
    }

    /// <summary>The road is 10 wide with an edge of 1, so its walls begin 6 meters from its middle.</summary>
    [Fact]
    public void AWallStandsBesideItsEdgeAndIsAsHighAsTheSettingsSay()
    {
        LandTriangle[] left = [.. Land.Walls.Where(triangle => IsNear(triangle, -6.25f, -50f))];
        LandTriangle[] right = [.. Land.Walls.Where(triangle => IsNear(triangle, 6.25f, -50f))];

        Assert.NotEmpty(left);
        Assert.Empty(right);
        float roadHeight = Land.Line.FindNearest(new Vector3(0f, 0f, -50f)).Place.Middle.Y;
        Assert.Equal(roadHeight + 1f, left.Max(GetHighest), 0.15f);
        Assert.All(left.SelectMany(GetCorners), corner => Assert.InRange(corner.X, -6.501f, -5.999f));

        static bool IsNear(LandTriangle triangle, float x, float z)
        {
            return Vector2.Distance(new Vector2(GetMiddle(triangle).X, GetMiddle(triangle).Z), new Vector2(x, z)) < 2f;
        }
    }

    [Fact]
    public void ABuildingHasItsHeightAndFacesOutward()
    {
        IReadOnlyList<ExactPoint> outline = Outline.Prepare(Plan.Buildings![0].Outline);
        LandTriangle[] building = [.. Land.Walls.Where(triangle => Outline.GetDistance(outline, ToFlat(GetMiddle(triangle))) < 0.01)];
        LandTriangle[] roof = [.. building.Where(triangle => GetFacing(triangle).Y > 0.5f)];

        Assert.Equal(4, roof.Length);
        Assert.Equal(12, building.Length - roof.Length);
        Assert.All(building.Except(roof), side =>
        {
            Vector3 outside = GetMiddle(side) + (GetFacing(side) * 0.5f);
            Assert.True(Outline.GetDistance(outline, ToFlat(outside)) > 0.1, $"The side at {GetMiddle(side)} faces inward.");
        });
        Assert.True(GetHighest(roof[0]) >= 6f);
        Assert.Equal(building, Land.Buildings[0].Triangles);
    }

    [Fact]
    public void ABuildingKnowsItsCornersAndWhatIsInside()
    {
        StandingBuilding building = Land.Buildings[0];

        Assert.Equal(6, building.Corners.Count);
        Assert.Contains(new Vector2(50f, -60f), building.Corners);
        Assert.True(building.Contains(new Vector2(45f, -45f)));
        Assert.True(building.Contains(new Vector2(55f, -65f)));
        Assert.False(building.Contains(new Vector2(55f, -45f)));
        Assert.Equal(6f, building.Top - building.Ground, 0.001f);
        Assert.True(building.Bottom < building.Ground);
    }

    [Fact]
    public void ThePointsOfThePlanCanBeFoundOnTheRoad()
    {
        Assert.Equal(Land.Line.PointDistances[2], Land.GetDistanceOf("c"));
        Assert.Contains("'nowhere'", Assert.Throws<ArgumentException>(() => Land.GetDistanceOf("nowhere")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSamePlanGivesTheSameLandInEveryDigit()
    {
        Land again = RoadBuilder.Build(Plan, RoadPlans.Settings);

        Assert.Equal(Land.Ground, again.Ground);
        Assert.Equal(Land.Walls, again.Walls);
    }

    [Fact]
    public void APlanWithMistakesIsNotBuilt()
    {
        RoadPlan plan = Plan with { Stretches = [new RoadStretch { From = "a", To = "nowhere" }] };

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => RoadBuilder.Build(plan, RoadPlans.Settings));

        Assert.Equal("SHV13001", exception.Code);
        Assert.Contains("'nowhere'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NumbersOutsideOfTheirRangeAreRefused()
    {
        RoadPlan plan = Plan with { Points = [.. Plan.Points.Select(point => point with { Width = float.NaN })] };

        Assert.Throws<ArgumentException>(() => RoadBuilder.Build(plan, RoadPlans.Settings));
        string message = Assert.Throws<ArgumentException>(
            () => RoadBuilder.FindMistakes(Plan, RoadPlans.Settings with { PieceLength = 0f }, RoadPlans.SurfaceNames)).Message;
        Assert.Contains("PieceLength is 0, but it must be from 1 to 10", message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHillRisesBesideTheRoadAndNotOnIt()
    {
        float highest = Land.Ground.Where(triangle => triangle.Surface == "grass").Max(GetHighest);

        Assert.InRange(highest, 11f, 16f);
        Assert.InRange(Land.Ground.Where(triangle => triangle.Surface != "grass").Max(GetHighest), 5.9f, 6.01f);
    }

    [Fact]
    public void TheFenceIsHigherThanTheGroundAllAround()
    {
        foreach (Vector3 corner in GetOutline(Land))
        {
            Assert.Contains(
                Land.Walls.SelectMany(GetCorners),
                place => place.X == corner.X && place.Z == corner.Z && MathF.Abs(place.Y - corner.Y - 2f) < 0.01f);
        }
    }

    private static void AssertIsWhole(Land land)
    {
        Assert.Empty(HoleFinder.FindHoles(land.Ground, GetOutline(land)));
        Assert.All(land.Ground, triangle => Assert.True(GetFacing(triangle).Y > 0.3f, $"The ground at {triangle.First} is too steep."));
        Assert.Equal(land.LowestHeight, land.Ground.SelectMany(GetCorners).Min(corner => corner.Y));
    }

    /// <summary>The corners along the outside of the ground, in order: far more would be found if there were a hole.</summary>
    private static IReadOnlyList<Vector3> GetOutline(Land land)
    {
        Vector3[] corners = [.. land.Ground.SelectMany(GetCorners).Distinct()];
        (float left, float right) = (corners.Min(corner => corner.X), corners.Max(corner => corner.X));
        (float far, float near) = (corners.Min(corner => corner.Z), corners.Max(corner => corner.Z));
        return
        [
            .. corners.Where(corner => corner.Z == near && corner.X < right).OrderBy(corner => corner.X),
            .. corners.Where(corner => corner.X == right && corner.Z > far).OrderByDescending(corner => corner.Z),
            .. corners.Where(corner => corner.Z == far && corner.X > left).OrderByDescending(corner => corner.X),
            .. corners.Where(corner => corner.X == left && corner.Z < near).OrderBy(corner => corner.Z),
        ];
    }

    private static Vector3[] GetCorners(LandTriangle triangle)
    {
        return [triangle.First, triangle.Second, triangle.Third];
    }

    private static Vector3 GetMiddle(LandTriangle triangle)
    {
        return (triangle.First + triangle.Second + triangle.Third) / 3f;
    }

    private static Vector3 GetFacing(LandTriangle triangle)
    {
        return Vector3.Normalize(Vector3.Cross(triangle.Second - triangle.First, triangle.Third - triangle.First));
    }

    private static float GetHighest(LandTriangle triangle)
    {
        return GetCorners(triangle).Max(corner => corner.Y);
    }

    private static FlatVector ToFlat(Vector3 place)
    {
        return new FlatVector(place.X, place.Z);
    }
}
