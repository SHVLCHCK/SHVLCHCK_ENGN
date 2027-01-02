// 270101_code
// 270101_documentation
using Shvlchck.Cars;

namespace Shvlchck.Races.Tests;

/// <summary>How a race ends, and what comes after it.</summary>
public sealed class RaceEndTests
{
    private const string Wide = "meadow-loop";

    /// <summary>The exact moment at the line counts, and not the step in which it was.</summary>
    [Fact]
    public void TheTimeOfARaceIsFromTheStartToTheLine()
    {
        RaceLab lab = new(Wide);
        lab.RunUntilTheWinner();
        Racer winner = lab.Race.Order[0];

        Assert.Equal(winner.Laps.Clock.FinishSeconds, winner.FinishSeconds);
        Assert.InRange(winner.FinishSeconds!.Value - winner.Laps.Clock.LastLapSeconds!.Value, 1.0, 5.0);
        Assert.Equal(lab.Race.Racers.Where(racer => racer.HasFinished).Min(racer => racer.FinishSeconds), winner.FinishSeconds);
    }

    /// <summary>A player who never moves comes last and has no time. The race ends nevertheless.</summary>
    [Fact]
    public void TheRaceIsOverSomeTimeAfterTheWinner()
    {
        RaceLab lab = new(Wide, settings: RaceLab.WithRules(rules => rules with { SecondsAfterWinner = 15f }));
        lab.RunToTheEnd();

        Assert.Equal((4, null, false), (lab.Race.GetPlaceOf(lab.Race.Player), lab.Race.Player.FinishSeconds, lab.Race.Player.HasFinished));
        Assert.All(lab.Race.Racers.Skip(1), racer => Assert.True(racer.HasFinished));
        float seconds = lab.Steps * RaceLab.StepSeconds;
        Assert.Equal(lab.Race.Order[0].FinishSeconds!.Value + 3.0 + 15.0, seconds, 0.1);

        // Now a computer drives the player's car, but the order stays.
        string[] order = [.. lab.Race.Order.Select(racer => racer.Name)];
        lab.Run(60 * 5);
        Assert.Equal(order, lab.Race.Order.Select(racer => racer.Name));
        Assert.NotEqual(0f, lab.Race.Player.Car.ForwardSpeed, 1f);
    }

    [Fact]
    public void AfterTheFinishTheComputerDrivesOnSlowlyAndTheTimesStay()
    {
        RaceSettings alone = RaceLab.WithRules(rules => rules with { PlayerStartPlace = 1 }) with { Drivers = [] };
        RaceLab lab = new(Wide, settings: alone);
        lab.Race.IsPlayerDrivenByComputer = true;
        lab.RunToTheEnd();
        Racer player = lab.Race.Player;
        double finish = player.FinishSeconds!.Value;
        float highest = 0f;

        for (int step = 0; step < 60 * 40; step++)
        {
            lab.Step(new CarControls(0f, 1f, 1f));
            highest = MathF.Max(highest, step > 600 ? player.Car.ForwardSpeed : 0f);
        }

        Assert.Equal((finish, 0, 1), (player.FinishSeconds, player.PutBackCount, player.Laps.Clock.LapTimes.Count));
        Assert.True(player.PlaceOnRoad.IsOnRoad);
        Assert.InRange(highest, 15f, 26f);
    }
}
