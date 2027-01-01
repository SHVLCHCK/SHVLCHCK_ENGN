// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Roads;

namespace Shvlchck.Races.Tests;

/// <summary>What computer drivers do in special moments. Whole races are in <see cref="WholeRaceTests"/>.</summary>
public sealed class DriverTests
{
    private const string Wide = "meadow-loop";
    private const string Narrow = "old-town";

    /// <summary>Beside the road, turned around, or in front of a wall: a driver comes back without being put back.</summary>
    [Theory]
    [InlineData(Wide, 11f, 0f)]
    [InlineData(Wide, -11f, 90f)]
    [InlineData(Wide, 0f, 180f)]
    [InlineData(Narrow, 2.5f, -90f)]
    [InlineData(Narrow, -2.5f, 90f)]
    public void ADriverComesBackAfterAMistake(string track, float toRight, float degreesToLeft)
    {
        RaceLab lab = new(track);
        lab.SkipCountdown();
        Racer racer = lab.Race.Racers[^1];
        StandingPlace place = lab.Track.GetStandingPlace(lab.Track.LineDistance - 72f, toRight);
        Quaternion turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(degreesToLeft));
        racer.PutAt(new StandingPlace(place.Ground + (Vector3.UnitY * 0.3f), place.Rotation * turned));

        for (int step = 0; step < 60 * 15; step++)
        {
            lab.Step(lab.FollowTheRoad());
        }

        Assert.Equal(0, racer.PutBackCount);
        Assert.True(racer.PlaceOnRoad.IsOnRoad, $"The car is {racer.PlaceOnRoad.ToRight} m beside the middle.");
        Assert.True(racer.Laps.Progress > 50f, $"The car came only {racer.Laps.Progress} m far.");
    }

    /// <summary>In the air beside the road is where no driving helps.</summary>
    [Fact]
    public void ADriverWhoCannotGetOnIsPutBack()
    {
        RaceLab lab = new(Wide);
        lab.SkipCountdown();
        Racer racer = lab.Race.Racers[1];
        RoadPlace road = lab.Track.Line.GetPlace(lab.Track.LineDistance - 12f);

        for (int step = 0; step < 60 * 9 && racer.PutBackCount == 0; step++)
        {
            racer.Car.Body.PlaceAt(road.Middle + (road.ToRight * 20f) + (Vector3.UnitY * 2f), Quaternion.Identity);
            lab.Step(default);
        }

        Assert.Equal(1, racer.PutBackCount);
        Assert.True(racer.PlaceOnRoad.IsOnRoad);
    }

    /// <summary>The player stands at the start, so all others are ahead and wait a little.</summary>
    [Fact]
    public void CatchingUpMakesTheLeadersWait()
    {
        Assert.Null(RaceLab.UsualSettings.CatchUp);
        CatchUpSettings catchUp = new() { FullDistance = 120f, Slower = 0.08f, Faster = 0.04f };
        RaceLab usual = new(Wide);
        RaceLab waiting = new(Wide, settings: RaceLab.UsualSettings with { CatchUp = catchUp });
        Parallel.Invoke(usual.RunUntilTheWinner, waiting.RunUntilTheWinner);

        double usualSeconds = usual.Race.Order[0].FinishSeconds!.Value;
        Assert.InRange(waiting.Race.Order[0].FinishSeconds!.Value - usualSeconds, 1.0, usualSeconds * 0.15);
        Assert.Equal((1.04f, 1f, 0.96f), (catchUp.GetFactor(-500f), catchUp.GetFactor(0f), catchUp.GetFactor(60f)));
    }

    /// <summary>Reading the files again in the middle of a race makes a new one. Nobody may let go of the steering wheel then.</summary>
    [Fact]
    public void AnotherRaceGoesOnWhereThisOneIs()
    {
        RaceLab lab = new(Narrow);
        lab.SkipCountdown();
        lab.Run(600);
        RaceLab next = new(Narrow, settings: RaceLab.WithRules(rules => rules with { Laps = 2 }));

        Assert.True(next.Race.TryContinueFrom(lab.Race));
        Assert.Equal(RaceState.Running, next.Race.State);
        Assert.Equal(lab.Race.Order.Select(racer => racer.Name), next.Race.Order.Select(racer => racer.Name));
        Assert.Equal(lab.Race.Racers.Select(racer => racer.Laps.Progress), next.Race.Racers.Select(racer => racer.Laps.Progress));
        next.Step(default);
        Assert.All(next.Race.Racers.Skip(1), racer => Assert.NotEqual(default, racer.Controls));

        Assert.False(new RaceLab(Wide).Race.TryContinueFrom(lab.Race));
        RaceDriver other = RaceLab.UsualSettings.Drivers[0] with { Name = "Somebody else" };
        RaceSettings changed = RaceLab.WithRules(rules => rules with { PlayerStartPlace = 1 }) with { Drivers = [other] };
        Assert.False(new RaceLab(Narrow, settings: changed).Race.TryContinueFrom(lab.Race));
    }
}
