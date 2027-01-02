// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Physics;
using Shvlchck.Roads;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadsides.Tests;

/// <summary>Where things stand beside a road, and where they do not.</summary>
public sealed class RoadsidePlannerTests
{
    private static readonly RoadPlan Road = RoadPlans.Rectangle with
    {
        Stretches = [new RoadStretch { From = "a", To = "b", LeftWall = true }],
        Buildings = [RoadPlans.CreateBuilding((60f, -60f), (60f, -40f), (90f, -40f), (90f, -60f))],
    };

    private static readonly Land Land = RoadBuilder.Build(Road, RoadPlans.Settings);

    private static readonly RoadsidePlan Plan = new()
    {
        Seed = 7,
        LeastSolidGap = 3f,
        Kinds = new Dictionary<string, ThingKind>
        {
            ["tree"] = new() { Width = 4f, Height = 7f, SizeVariation = 0.3f, Solid = new SolidPart { Width = 0.6f, Surface = "stone" } },
            ["bush"] = new() { Width = 2f, Height = 1f },
            ["post"] = new() { Width = 0.2f, Height = 1f },
            ["sign"] = new() { Width = 2f, Height = 1.5f, Depth = 0.1f },
        },
    };

    private static readonly RoadsidePlan Full = Plan with
    {
        CornerSigns = new CornerSigns { Kind = "sign", MostRadius = 30f, Count = 3, Gap = 8f, Distance = 4f },
        Rows =
        [
            new ThingRow { Kinds = ["post"], Side = RowSide.Both, Gap = 20f, Distance = 1.5f },
            new ThingRow { Kinds = ["tree", "bush"], Side = RowSide.Left, From = "b", To = "c", Gap = 10f, Distance = 8f },
        ],
        Groups =
        [
            new ThingGroup { Kinds = ["tree", "bush"], Count = 400, Nearest = 2f, Farthest = 60f, Together = 5, Spread = 15f },
            new ThingGroup { Kinds = ["bush"], Count = 200, Nearest = 0f, Farthest = 20f },
        ],
        Things = [new SingleThing { Kind = "tree", X = 120f, Z = -50f, Degrees = 90f }],
    };

    [Fact]
    public void TheSamePlanAlwaysGivesTheSameThingsAndAnotherSeedGivesOthers()
    {
        IReadOnlyList<StandingThing> things = RoadsidePlanner.Place(Full, Road, Land);

        Assert.Equal(things, RoadsidePlanner.Place(Full, Road, Land));
        Assert.NotEqual(things, RoadsidePlanner.Place(Full with { Seed = 8 }, Road, Land));
        Assert.All(Full.Kinds.Keys, kind => Assert.Contains(things, thing => thing.Kind == kind));
    }

    [Fact]
    public void NothingStandsOnTheRoadInABuildingOrInSomethingElse()
    {
        IReadOnlyList<StandingThing> things = RoadsidePlanner.Place(Full, Road, Land);
        Assert.InRange(things.Count, 150, 700);

        foreach (StandingThing thing in things)
        {
            float fromRoad = MathF.Abs(Land.Line.FindNearest(thing.Foot).ToRight) - 5f - RoadPlans.Settings.EdgeWidth;
            Assert.True(fromRoad >= (thing.Width / 2f) - 0.01f, $"{thing} is on the road.");
            Assert.True(thing.Kind != "tree" || fromRoad >= Plan.LeastSolidGap - 0.01f, $"{thing} stops cars close to the road.");
            Assert.False(Land.Buildings[0].Contains(new Vector2(thing.Foot.X, thing.Foot.Z)), $"{thing} is in the building.");
        }

        StandingThing[] large = [.. things.Where(thing => thing.Width >= 1f)];

        for (int index = 0; index < large.Length; index++)
        {
            Assert.All(large.Skip(index + 1), other => Assert.True(
                Vector3.Distance(large[index].Foot, other.Foot) >= (large[index].Width + other.Width) * 0.34f, $"{large[index]} is in {other}."));
        }
    }

    /// <summary>The physics looks along the road, from the eyes of drivers. High things on the inner side of a corner would be in the way.</summary>
    [Fact]
    public void NothingHidesTheNextPartOfTheRoad()
    {
        RoadsidePlan inner = Plan with
        {
            Kinds = new Dictionary<string, ThingKind>
            {
                ["pillar"] = new() { Width = 1f, Height = 7f, Solid = new SolidPart { Width = 1f, Surface = "stone" } },
                ["bush"] = new() { Width = 1f, Height = 1f },
            },
            Rows = [new ThingRow { Kinds = ["pillar"], Side = RowSide.Right, Gap = 4f, Distance = 4f }],
        };
        IReadOnlyList<StandingThing> pillars = RoadsidePlanner.Place(inner, Road, Land);
        PhysicsWorld world = CreateWorld(RoadsidePlanner.CreateSolidParts(inner, pillars));

        for (float distance = 1f; distance < Land.Line.Length; distance += 3f)
        {
            Vector3 eye = Land.Line.GetPlace(distance).Center + (Vector3.UnitY * 2f);

            foreach (float ahead in new[] { 20f, 30f, 40f, 50f })
            {
                Vector3 way = Land.Line.GetPlace(distance + ahead).Center + (Vector3.UnitY * 0.5f) - eye;
                Assert.Null(world.LookAlong(eye, Vector3.Normalize(way), way.Length()));
            }
        }

        // Low things are allowed there, so some pillars were left out because of their height.
        RoadsidePlan low = inner with { Rows = [inner.Rows![0] with { Kinds = ["bush"] }] };
        Assert.InRange(pillars.Count, 20, RoadsidePlanner.Place(low, Road, Land).Count - 5);
    }

    [Fact]
    public void TheSignsOfACornerAreOnItsOuterSideAndFaceTheDrivers()
    {
        StandingThing[] signs = [.. RoadsidePlanner.Place(Full, Road, Land).Where(thing => thing.Kind == "sign")];
        Assert.Equal(12, signs.Length);

        foreach (StandingThing sign in signs)
        {
            // The road goes clockwise, so each corner goes to the right, and its outer side is the left one.
            RoadPosition position = Land.Line.FindNearest(sign.Foot);
            Vector3 front = Vector3.Transform(Vector3.UnitZ, sign.Rotation);
            Vector3 toDriver = Vector3.Normalize(Land.Line.GetPlace(position.Place.Distance - 30f).Center - sign.Foot);
            Assert.True(position.ToRight < 0f);
            Assert.False(sign.IsForLeftCorner);
            Assert.InRange(Vector3.Dot(front, toDriver), 0.9f, 1f);
        }
    }

    [Fact]
    public void AThingIsAsDeepAsItIsWideUnlessItsKindSaysMore()
    {
        IReadOnlyList<StandingThing> things = RoadsidePlanner.Place(Full, Road, Land);

        Assert.All(things.Where(thing => thing.Kind != "sign"), thing => Assert.Equal(thing.Width, thing.Depth));
        Assert.All(things.Where(thing => thing.Kind == "sign"), sign => Assert.Equal(0.1f, sign.Depth));
    }

    [Fact]
    public void AThingThatIsDeeperThanWideIsAMistake()
    {
        RoadsidePlan plan = Plan with { Kinds = new Dictionary<string, ThingKind> { ["wall"] = new() { Width = 1f, Height = 1f, Depth = 2f } } };

        Assert.Contains("'wall'", Assert.Single(RoadsidePlanner.FindMistakes(plan, Road, ["stone"])), StringComparison.Ordinal);
    }

    [Fact]
    public void ARowIsOnlyBetweenItsPoints()
    {
        RoadsidePlan plan = Plan with { Rows = [new ThingRow { Kinds = ["bush"], Side = RowSide.Left, From = "b", To = "c", Gap = 10f, Distance = 5f }] };
        IReadOnlyList<StandingThing> things = RoadsidePlanner.Place(plan, Road, Land);

        Assert.InRange(things.Count, 15, 20);
        Assert.All(things, thing => Assert.InRange(
            Land.Line.FindNearest(thing.Foot).Place.Distance, Land.GetDistanceOf("b"), Land.GetDistanceOf("c")));
    }

    [Theory]
    [InlineData(0f, -50f)]
    [InlineData(75f, -50f)]
    [InlineData(5000f, 0f)]
    public void ASingleThingWithoutRoomIsAMistakeThatNamesIt(float x, float z)
    {
        RoadsidePlan plan = Plan with { Things = [new SingleThing { Kind = "tree", X = x, Z = z }] };
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => RoadsidePlanner.Place(plan, Road, Land));

        Assert.Equal("SHV38001", mistake.Code);
        Assert.Contains(FormattableString.Invariant($"The 'tree' at x {x} and z {z} has no room there"), mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryMistakeInAPlanIsFoundAtOnce()
    {
        RoadsidePlan plan = Plan with
        {
            CornerSigns = Full.CornerSigns! with { Kind = "arrow" },
            Rows =
            [
                new ThingRow { Kinds = ["post"], Side = RowSide.Both, From = "a", To = "nowhere", Gap = 20f, Distance = 1f },
                new ThingRow { Kinds = [], Side = RowSide.Both, From = "a", Gap = 20f, Distance = 1f },
                new ThingRow { Kinds = ["post"], Side = RowSide.Both, From = "a", To = "a", Gap = 20f, Distance = 1f },
            ],
            Groups = [new ThingGroup { Kinds = ["tree"], Count = 1, Nearest = 9f, Farthest = 2f }],
        };
        string[] mistakes = [.. RoadsidePlanner.FindMistakes(plan, Road, ["tar"])];

        Assert.Equal(
            [
                "The list of corner signs needs a kind with the name 'arrow', and there is none. There are: tree, bush, post, sign.",
                "The kind 'tree' needs a surface with the name 'stone', and there is none. There are: tar.",
                "Row 1 needs a point of the road with the name 'nowhere', and there is none.",
                "Row 2 has no kinds. Name at least one.",
                "Row 2 has only one of 'from' and 'to'. Give it both, or none for the whole road.",
                "Row 3 ends at the point 'a', where it begins. Leave out both for the whole road.",
                "Group 1 begins 9 m from the road and ends 2 m from it. Make 'farthest' larger.",
            ],
            mistakes);
        Assert.Empty(RoadsidePlanner.FindMistakes(Full, Road, RoadPlans.SurfaceNames));
        Assert.Throws<ShvlchckException>(() => RoadsidePlanner.Place(plan, Road, Land));
    }

    /// <summary>A ball that rolls against a tree from any side stops at its trunk. One that rolls through a bush does not.</summary>
    [Fact]
    public void OnlyTheSolidPartStopsSomething()
    {
        RoadsidePlan plan = Plan with
        {
            Things = [new SingleThing { Kind = "tree", X = 120f, Z = -50f, Degrees = 20f }, new SingleThing { Kind = "bush", X = 150f, Z = -50f }],
        };
        IReadOnlyList<StandingThing> things = RoadsidePlanner.Place(plan, Road, Land);
        PhysicsWorld world = CreateWorld(RoadsidePlanner.CreateSolidParts(plan, things));

        for (float degrees = 0f; degrees < 360f; degrees += 15f)
        {
            Vector3 way = Vector3.Transform(Vector3.UnitX, Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(degrees)));
            LineHit? tree = world.LookAlong(things[0].Foot + Vector3.UnitY - (way * 10f), way, 20f);
            Assert.InRange(tree!.Value.Distance, 9.69f, 9.75f);
            Assert.Null(world.LookAlong(things[1].Foot + (Vector3.UnitY * 0.5f) - (way * 10f), way, 20f));
        }
    }

    [Fact]
    public void TheLimitsInCodeAreThoseOfTheSchema()
    {
        SettingsLimits.AssertSameAsInAFile(Plan, plan => plan.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(Plan.Kinds["tree"], kind => kind.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(Plan.Kinds["tree"].Solid!, solid => solid.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(Full.CornerSigns!, signs => signs.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(Full.Rows![0], row => row.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(Full.Groups![0], group => group.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(Full.Things![0], thing => thing.ThrowIfWrong());
    }

    private static PhysicsWorld CreateWorld(IReadOnlyList<LandTriangle> triangles)
    {
        SurfaceBuilder builder = new();

        foreach (LandTriangle triangle in triangles)
        {
            builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, new SurfaceMaterial { Friction = 1f, RollingResistance = 0f, Bounciness = 0f });
        }

        PhysicsWorld world = new() { Gravity = Vector3.Zero };
        world.Add(builder.Build());
        return world;
    }
}
