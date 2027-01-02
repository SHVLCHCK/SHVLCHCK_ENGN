// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Races;
using Shvlchck.Races.Tests;

namespace Shvlchck.RaceViews.Tests;

/// <summary>What the words of a race say at each moment.</summary>
public sealed class RaceSignsTests
{
    private static readonly RaceSettings Alone = RaceLab.WithRules(rules => rules with { PlayerStartPlace = 1, Laps = 2 }) with { Drivers = [] };

    [Fact]
    public void TheCountdownEndsWithAWordAndThenThereIsNothing()
    {
        RaceLab lab = new("meadow-loop", settings: Alone);
        List<string?> messages = [];

        for (int step = 0; step < 60 * 6; step++)
        {
            string? message = RaceSigns.GetMessage(TestLooks.Signs, lab.Race);

            if (messages.Count == 0 || messages[^1] != message)
            {
                messages.Add(message);
            }

            lab.Step(default);
        }

        Assert.Equal(["3", "2", "1", "Go", null], messages);
    }

    [Fact]
    public void TheLinesFollowTheRaceAndEachLapHasItsTime()
    {
        RaceLab lab = new("meadow-loop", settings: Alone);
        lab.Race.IsPlayerDrivenByComputer = true;
        Assert.Equal(["Place 1 of 1", "Lap 1 of 2", "0:00.00 / 0:00.00"], RaceSigns.GetLines(TestLooks.Signs, lab.Race));

        while (lab.Race.Player.Laps.Clock.LapNumber < 2)
        {
            lab.Step(default);
        }

        Assert.Equal("Lap 2 of 2", RaceSigns.GetLines(TestLooks.Signs, lab.Race)[1]);
        Assert.StartsWith("Lap 0:", RaceSigns.GetMessage(TestLooks.Signs, lab.Race), StringComparison.Ordinal);
        lab.Run(90);
        Assert.Null(RaceSigns.GetMessage(TestLooks.Signs, lab.Race));
    }

    [Fact]
    public void AWarningComesForTheWrongWayAndForACheckpointThatWasLeftOut()
    {
        RaceLab lab = new("meadow-loop", settings: Alone);
        lab.SkipCountdown();
        Racer player = lab.Race.Player;

        // Turned around behind the first checkpoint, the car drives back.
        PutBehindLine(10f, turned: false);
        player.Car.Body.Velocity = player.Car.Forward * 20f;
        lab.Run(60);
        PutBehindLine(-60f, turned: true);
        Run(150);
        Assert.Equal("Wrong way", RaceSigns.GetMessage(TestLooks.Signs, lab.Race));

        // Two checkpoints farther, the car has left one out.
        int next = player.Laps.Clock.NextCheckpoint + 1;
        float place = lab.Track.Checkpoints[next].Place.Distance - lab.Track.LineDistance;
        PutBehindLine(-lab.Track.Line.Wrap(place) + 8f, turned: false);
        player.Car.Body.Velocity = player.Car.Forward * 20f;
        Run(60);
        Assert.Equal("Missed", RaceSigns.GetMessage(TestLooks.Signs, lab.Race));

        void PutBehindLine(float meters, bool turned)
        {
            StandingPlace standing = lab.Track.GetStandingPlace(lab.Track.LineDistance - meters);
            Quaternion around = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turned ? MathF.PI : 0f);
            player.Car.StandAt(standing with { Rotation = standing.Rotation * around });
        }

        void Run(int steps)
        {
            lab.Run(steps, new CarControls(1f, 0f, 0f));
        }
    }
}
