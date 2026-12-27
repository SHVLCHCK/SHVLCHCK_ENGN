// 261227_code
// 261227_documentation
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Roadworks.Tests.Roads;

/// <summary>Each mistake must be found, and the text must say where it is and what to change.</summary>
public sealed class RoadChecksTests
{
    private static readonly RoadPlan Good = RoadPlans.Rectangle;

    [Fact]
    public void AGoodRoadHasNoMistakes()
    {
        Assert.Empty(FindMistakes(Good));
    }

    [Fact]
    public void ACornerThatIsTooTightForItsWidthIsFound()
    {
        string mistake = FindOne(ChangePoint(1, point => point with { Radius = 8f }));

        Assert.Contains("point 'b' is too tight", mistake, StringComparison.Ordinal);
        Assert.Contains("its radius is 8.0 m, and it must be at least 9.0 m", mistake, StringComparison.Ordinal);
        Assert.Empty(FindMistakes(ChangePoint(1, point => point with { Radius = 9f })));
    }

    [Fact]
    public void CornersThatDoNotFitBetweenTheirPointsAreFound()
    {
        string mistake = FindOne(ChangePoint(1, point => point with { Radius = 85f }));

        Assert.Contains("point 'a' and point 'b' do not fit", mistake, StringComparison.Ordinal);
        Assert.Contains("they need 105.0 m, and the points are 100.0 m apart", mistake, StringComparison.Ordinal);
    }

    [Fact]
    public void ARoadThatCrossesItselfIsFound()
    {
        // An eight: the last two points are swapped.
        RoadPlan plan = Good with { Points = [Good.Points[0], Good.Points[1], Good.Points[3], Good.Points[2]] };

        IReadOnlyList<string> mistakes = FindMistakes(plan);

        Assert.Contains(mistakes, mistake => mistake.Contains("crosses or touches the road after", StringComparison.Ordinal)
            && mistake.Contains("near x 100 and z -50", StringComparison.Ordinal));
    }

    /// <summary>There are no bridges. A road above another one is still a crossing.</summary>
    [Fact]
    public void ABridgeIsACrossingToo()
    {
        RoadPlan plan = Good with
        {
            Points =
            [
                Good.Points[0], Good.Points[1], Good.Points[3] with { Height = 15f }, Good.Points[2] with { Height = 15f },
            ],
        };

        Assert.Contains(FindMistakes(plan), mistake => mistake.Contains("crosses or touches", StringComparison.Ordinal));
    }

    [Fact]
    public void TwoPartsThatAreTooCloseAreFound()
    {
        // The corner at the near side goes in, almost up to the far straight. 17 m must be between the middle lines.
        RoadPlan Dent(float z)
        {
            return Good with
            {
                Points =
                [
                    .. Good.Points, RoadPlans.Point("e", 140f, 0f), RoadPlans.Point("f", 140f, z), RoadPlans.Point("g", 60f, z),
                    RoadPlans.Point("h", 60f, 0f),
                ],
            };
        }

        Assert.Empty(FindMistakes(Dent(-82f)));
        IReadOnlyList<string> mistakes = FindMistakes(Dent(-85f));
        Assert.NotEmpty(mistakes);
        Assert.All(mistakes, mistake => Assert.Contains("comes too close to the road after", mistake, StringComparison.Ordinal));
        Assert.Contains("must be 17.0 m apart there, and are 15.0 m apart", mistakes[0], StringComparison.Ordinal);
    }

    [Fact]
    public void AHairpinIsNoRoadThatIsTooClose()
    {
        RoadPlan plan = Good with
        {
            Points =
            [
                RoadPlans.Point("a", 0f, 0f, 10f), RoadPlans.Point("b", 0f, -100f, 10f), RoadPlans.Point("c", 20f, -100f, 10f),
                RoadPlans.Point("d", 20f, 0f, 10f),
            ],
        };

        Assert.Empty(FindMistakes(plan));
    }

    [Fact]
    public void APointWhereTheRoadTurnsBackIsFound()
    {
        RoadPlan plan = Good with
        {
            Points = [RoadPlans.Point("a", 0f, 0f), RoadPlans.Point("b", 0f, -100f), RoadPlans.Point("c", 5f, 50f)],
        };

        Assert.Contains(FindMistakes(plan), mistake => mistake.Contains("turns back at point 'b'", StringComparison.Ordinal));
    }

    [Fact]
    public void ARoadThatIsTooSteepIsFound()
    {
        string[] mistakes = [.. FindMistakes(ChangePoint(2, point => point with { Height = 30f }))];

        Assert.Equal(2, mistakes.Length);
        Assert.Contains("between point 'b' and point 'c' is too steep", mistakes[0], StringComparison.Ordinal);
        Assert.Contains("between point 'c' and point 'd' is too steep", mistakes[1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-10f, 8f, true)]
    [InlineData(-10f, -5f, true)]
    [InlineData(7f, 20f, false)]
    [InlineData(-20f, -7f, false)]
    public void ABuildingOnTheRoadIsFound(float left, float right, bool isMistake)
    {
        RoadPlan plan = Good with { Buildings = [RoadPlans.CreateBuilding((left, -60f), (right, -60f), (right, -40f), (left, -40f))] };

        IReadOnlyList<string> mistakes = FindMistakes(plan);

        Assert.Equal(isMistake ? 1 : 0, mistakes.Count);
        Assert.All(mistakes, mistake => Assert.Contains("Building 1 stands on the road after point 'a'", mistake, StringComparison.Ordinal));
    }

    [Fact]
    public void ABuildingWithoutAProperOutlineIsFound()
    {
        RoadPlan plan = Good with
        {
            Buildings =
            [
                RoadPlans.CreateBuilding((50f, -50f), (60f, -50f), (70f, -50f)),
                RoadPlans.CreateBuilding((50f, -50f), (60f, -60f), (60f, -50f), (50f, -62f)),
            ],
        };

        IReadOnlyList<string> mistakes = FindMistakes(plan);

        Assert.Equal(2, mistakes.Count);
        Assert.Contains("Building 1 needs at least 3 corners", mistakes[0], StringComparison.Ordinal);
        Assert.Contains("building 2 crosses itself", mistakes[1], StringComparison.Ordinal);
    }

    [Fact]
    public void AllWrongNamesAreFoundAtOnce()
    {
        RoadPlan plan = ChangePoint(3, point => point with { Name = "a" }) with
        {
            Surface = "ice",
            Stretches = [new RoadStretch { From = "b", To = "nowhere", Surface = "mud" }, new RoadStretch { From = "c", To = "c" }],
        };

        string all = string.Join('\n', FindMistakes(plan));

        Assert.Contains("no surface with the name 'ice'", all, StringComparison.Ordinal);
        Assert.Contains("no surface with the name 'mud'", all, StringComparison.Ordinal);
        Assert.Contains("More than one point has the name 'a'", all, StringComparison.Ordinal);
        Assert.Contains("needs a point with the name 'nowhere'", all, StringComparison.Ordinal);
        Assert.Contains("The stretch from 'c' ends at the same point", all, StringComparison.Ordinal);
    }

    [Fact]
    public void ARoadNeedsThreePointsAtDifferentPlaces()
    {
        Assert.Contains("at least 3 points", FindOne(Good with { Points = [.. Good.Points.Take(2)] }), StringComparison.Ordinal);
        RoadPlan plan = Good with { Points = [.. Good.Points, RoadPlans.Point(null, 0f, 0f)] };
        Assert.Contains("Point 5 and point 'a' are at the same place", FindOne(plan), StringComparison.Ordinal);
    }

    /// <summary>A mistyped place must not fill the memory with ground.</summary>
    [Fact]
    public void ALandThatIsTooLargeIsFound()
    {
        RoadPlan plan = Good with { Points = [.. Good.Points.Select(point => point with { X = point.X * 24f, Z = point.Z * 24f })] };

        Assert.Contains("fields, and at most", FindOne(plan), StringComparison.Ordinal);
    }

    private static RoadPlan ChangePoint(int index, Func<RoadPoint, RoadPoint> change)
    {
        return Good with { Points = [.. Good.Points.Select((point, number) => number == index ? change(point) : point)] };
    }

    private static string FindOne(RoadPlan plan)
    {
        return Assert.Single(FindMistakes(plan));
    }

    private static IReadOnlyList<string> FindMistakes(RoadPlan plan)
    {
        return RoadChecks.FindMistakes(plan, RoadPlans.Settings, RoadPlans.SurfaceNames);
    }
}
