// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;

namespace Shvlchck.Races.Tests;

/// <summary>The start of a race, its places, and cars that are put back. Whole races are in <see cref="WholeRaceTests"/>.</summary>
public sealed class RaceTests
{
    private const string Wide = "meadow-loop";

    [Fact]
    public void TheCarsStandBehindEachOtherInTheOrderOfTheFile()
    {
        RaceLab lab = new(Wide, settings: RaceLab.WithRules(rules => rules with { PlayerStartPlace = 2 }));
        RaceRules rules = lab.Settings.Rules;

        Assert.Equal(["Red", "You", "Ruby", "Rose"], lab.Race.Order.Select(racer => racer.Name));
        Assert.Equal(2, lab.Race.GetPlaceOf(lab.Race.Player));

        foreach ((int index, Racer racer) in lab.Race.Order.Index())
        {
            float behindLine = lab.Track.Line.GetWayAhead(racer.PlaceOnRoad.Place.Distance, lab.Track.LineDistance);
            Assert.Equal(rules.StartDistance + (index * rules.StartGap), behindLine, 0.1f);
            Assert.Equal(index % 2 == 0 ? -rules.StartSide : rules.StartSide, racer.PlaceOnRoad.ToRight, 0.05f);
            Assert.Equal(-behindLine, racer.Laps.Progress, 0.01f);
        }
    }

    [Fact]
    public void InTheCountdownNobodyDrivesAndOnlyTheSteeringWheelOfThePlayerMoves()
    {
        RaceLab lab = new(Wide);
        Vector3[] before = [.. lab.Race.Racers.Select(racer => racer.Car.Body.Position)];
        lab.Run(120, new CarControls(1f, 0f, 1f));

        Assert.Equal(RaceState.Countdown, lab.Race.State);
        Assert.Equal(1f, lab.Race.SecondsUntilStart, 0.01f);
        Assert.Equal(1f, lab.Race.Player.Car.Steering, 0.01f);
        Assert.All(lab.Race.Racers.Index(), row =>
            Assert.True(Vector3.Distance(before[row.Index], row.Item.Car.Body.Position) < 0.1f, $"{row.Item.Name} moved."));
        Assert.Equal(0.0, lab.Race.Player.Laps.Clock.Seconds);

        lab.Race.PutBack(lab.Race.Player);
        Assert.Equal(0, lab.Race.Player.PutBackCount);
    }

    [Fact]
    public void ThePlacesFollowTheCars()
    {
        RaceLab lab = new(Wide);
        lab.SkipCountdown();
        lab.Race.Player.PutAt(lab.Track.GetStandingPlace(lab.Track.LineDistance - 5f, 5f));
        lab.Step(default);
        Assert.Equal(1, lab.Race.GetPlaceOf(lab.Race.Player));

        // The three others drive past the player, who stands.
        lab.Run(60 * 10);
        Assert.Equal(4, lab.Race.GetPlaceOf(lab.Race.Player));
    }

    [Fact]
    public void ACarIsPutBackWhereNoOtherCarStands()
    {
        RaceLab lab = new(Wide);
        lab.SkipCountdown();
        Racer standing = lab.Race.Racers[1];
        float start = lab.Track.LineDistance - lab.Settings.Rules.StartDistance;
        standing.PutAt(lab.Track.GetStandingPlace(start));
        lab.Race.PutBack(lab.Race.Player);

        float gap = Vector3.Distance(standing.Car.Body.Position, lab.Race.Player.Car.Body.Position);
        Assert.InRange(gap, lab.Settings.Rules.PutBackGap - 0.5f, lab.Settings.Rules.PutBackGap * 3.5f);
        Assert.Equal(1, lab.Race.Player.PutBackCount);
        Assert.Equal(0f, lab.Race.Player.PlaceOnRoad.ToRight, 0.05f);
    }

    [Fact]
    public void ACarThatFallsOutOfTheWorldIsPutBack()
    {
        RaceLab lab = new(Wide);
        lab.SkipCountdown();
        lab.Race.Player.Car.Body.PlaceAt(new Vector3(0f, -200f, 0f), Quaternion.Identity);
        lab.Step(default);
        Assert.Equal(1, lab.Race.Player.PutBackCount);
        Assert.True(lab.Race.Player.PlaceOnRoad.IsOnRoad);
    }

    /// <summary>A few lists grow when a car touches more than ever before. In all other steps, nothing is thrown away.</summary>
    [Fact]
    public void AStepOfARaceMakesNoGarbage()
    {
        RaceLab lab = new(Wide);
        int stepsWithGarbage = 0;

        for (int step = 0; step < 1500; step++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            lab.Step(new CarControls(0.5f, 0f, 0f));

            // The countdown and the beginning of the race warm everything up.
            stepsWithGarbage += step > 600 && GC.GetAllocatedBytesForCurrentThread() > before ? 1 : 0;
        }

        Assert.InRange(stepsWithGarbage, 0, 10);
    }
}
