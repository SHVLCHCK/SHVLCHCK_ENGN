// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;

namespace Shvlchck.Races.Tests;

/// <summary>What the player does in a race of these tests.</summary>
public enum PlayerKind
{
    /// <summary>Follows the middle of the road, and looks at nobody.</summary>
    Good,

    /// <summary>Presses the pedals and steers without any sense, and is put back now and then.</summary>
    Wild,

    /// <summary>Stands at the front of the start and never moves, so that all others must go around.</summary>
    Standing,

    /// <summary>Brakes hard and steers across the road in front of the others every few seconds.</summary>
    Blocking,
}

/// <summary>Whole races on roads like those of Roadworks, with all kinds of players. They only look for trouble, and balance nothing.</summary>
public sealed class WholeRaceTests
{
    /// <summary>One lap is enough, because the cars are close to each other in it.</summary>
    [Fact]
    public void EveryDriverFinishesEveryTrackWhateverThePlayerDoes()
    {
        PlayerKind[] players = Enum.GetValues<PlayerKind>();
        string[] tracks = [.. TestTrack.All.Keys];
        ParallelOptions options = new() { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount / 2, 1) };
        Parallel.For(0, players.Length * tracks.Length, options, number =>
            Watch(tracks[number / players.Length], players[number % players.Length], seed: number % players.Length));
    }

    /// <summary>The same seed gives the same race, digit for digit, and another seed gives another one.</summary>
    [Fact]
    public void TheSameSeedGivesTheSameRace()
    {
        string[] races = new string[3];
        Parallel.For(0, races.Length, number =>
        {
            RaceLab lab = new("old-town", seed: number == 2 ? 8 : 7);

            for (int step = 0; step < 60 * 40; step++)
            {
                lab.Step(lab.FollowTheRoad());
            }

            races[number] = string.Join('\n', lab.Race.Racers.Select(racer => $"{racer.Name} {racer.Car.Body.Position} {racer.Laps.Progress}"));
        });

        Assert.Equal(races[0], races[1]);
        Assert.NotEqual(races[0], races[2]);
    }

    private static void Watch(string track, PlayerKind player, int seed)
    {
        RaceLab lab = new(
            track, seed: seed, settings: RaceLab.WithRules(rules => rules with { PlayerStartPlace = player == PlayerKind.Standing ? 1 : 4 }));
        RandomNumbers random = new(seed);
        CarControls wildControls = default;

        while (lab.Race.Racers.Any(racer => !racer.IsPlayer && !racer.HasFinished))
        {
            if (lab.Steps % 40 == 0)
            {
                wildControls = new CarControls(
                    random.NextInteger(0, 3) == 0 ? 0f : 1f, random.NextInteger(0, 5) == 0 ? 1f : 0f, random.NextInteger(-1, 1));
            }

            if (player == PlayerKind.Wild && lab.Steps % 900 == 899)
            {
                lab.Race.PutBack(lab.Race.Player);
            }

            lab.Step(player switch
            {
                PlayerKind.Wild => wildControls,
                PlayerKind.Standing => default,
                PlayerKind.Blocking when lab.Steps % 600 > 480 => new CarControls(0f, 1f, 1f),
                _ => lab.FollowTheRoad(),
            });
            Check(lab, $"{track}, {player}, step {lab.Steps}");
        }
    }

    private static void Check(RaceLab lab, string moment)
    {
        Assert.True(lab.Steps < 60 * 110, $"Somebody does not finish: {moment}.");

        foreach (Racer racer in lab.Race.Racers)
        {
            foreach (Racer other in lab.Race.Racers)
            {
                float distance = Vector3.Distance(racer.Car.Body.Position, other.Car.Body.Position);
                Assert.True(racer == other || distance > 0.9f, $"{racer.Name} is inside {other.Name}: {moment}.");
            }

            if (!racer.IsPlayer)
            {
                float height = racer.Car.Body.Position.Y - racer.PlaceOnRoad.Place.Middle.Y;
                Assert.True(!racer.PlaceOnRoad.IsOnRoad || height < 2f, $"{racer.Name} is {height} m above the road: {moment}.");
                Assert.True(racer.PutBackCount <= 2, $"{racer.Name} is put back all the time: {moment}.");
            }
        }
    }
}
