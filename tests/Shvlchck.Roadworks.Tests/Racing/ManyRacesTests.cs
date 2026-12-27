// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;

namespace Shvlchck.Roadworks.Tests.Racing;

/// <summary>What the player does in a race of the tests.</summary>
internal enum PlayerKind
{
    /// <summary>Follows the middle of the road quickly, and looks at nobody.</summary>
    Good,

    /// <summary>Presses the pedals and steers without any sense, and is put back now and then.</summary>
    Wild,

    /// <summary>Stands at the front of the start and never moves, so that all others must go around.</summary>
    Standing,

    /// <summary>Brakes hard and steers across the road in front of the others every few seconds.</summary>
    Blocking,
}

/// <summary>
/// Whole races with all kinds of players. Every computer driver must finish, none may stay stuck, no car may get through another one,
/// and none may fly off.
/// </summary>
public sealed class ManyRacesTests
{
    /// <summary>With more, this looks at more races and takes longer. It has passed with 12.</summary>
    private const int SeedsPerPlayer = 2;

    /// <summary>The bars of two cars overlap by less than this in a hard hit, in meters. A car is 1.7 m wide.</summary>
    private const float DeepestOverlap = 0.05f;

    /// <summary>Races of one lap are enough for most of this, because the cars are close to each other in the first lap.</summary>
    [Theory]
    [MemberData(nameof(RaceLab.TrackNames), MemberType = typeof(RaceLab))]
    public void EveryDriverFinishes(string fileName)
    {
        PlayerKind[] players = Enum.GetValues<PlayerKind>();
        ParallelOptions options = new() { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount / 2, 1) };

        Parallel.For(0, players.Length * SeedsPerPlayer, options, number =>
            Watch(fileName, players[number % players.Length], seed: number, laps: 1));
    }

    /// <summary>A whole race on each track, with a good player. Here nobody needs any help.</summary>
    [Fact]
    public void WholeRacesAreCloseAndNobodyIsPutBack()
    {
        Parallel.ForEach(RaceLab.Tracks.Keys, fileName =>
        {
            RaceLab lab = Watch(fileName, PlayerKind.Good, seed: 20, TestFiles.Game.Race.Laps);

            Assert.All(lab.Race.Racers, racer => Assert.Equal(0, racer.PutBackCount));
            double[] times = [.. lab.Race.Racers.Skip(1).Select(racer => racer.FinishSeconds!.Value)];
            Assert.InRange(times.Max() - times.Min(), 3.0, 45.0);
        });
    }

    private static RaceLab Watch(string fileName, PlayerKind player, int seed, int laps)
    {
        RaceFile rules = TestFiles.Game.Race with { Laps = laps, PlayerStartPlace = player == PlayerKind.Standing ? 1 : 4 };
        RaceLab lab = new(fileName, seed, rules: rules);
        RandomNumbers random = new(seed);
        CarControls wildControls = default;
        string race = $"{fileName}, {player}, seed {seed}";

        while (lab.Race.Racers.Any(racer => !racer.IsPlayer && !racer.HasFinished))
        {
            if (lab.Steps % 40 == 0)
            {
                wildControls = new CarControls(
                    random.NextInteger(0, 3) == 0 ? 0f : 1f, random.NextInteger(0, 5) == 0 ? 1f : 0f, random.NextInteger(-1, 1));
            }

            if (player == PlayerKind.Wild && lab.Steps % 900 == 899)
            {
                lab.Drive.PutBack();
            }

            lab.Step(player switch
            {
                PlayerKind.Good => lab.DecideLikeAPlayer(),
                PlayerKind.Wild => wildControls,
                PlayerKind.Blocking when lab.Steps % 600 > 480 => new CarControls(0f, 1f, 1f),
                PlayerKind.Blocking => lab.DecideLikeAPlayer(),
                _ => default,
            });
            Check(lab, race);
        }

        return lab;
    }

    private static void Check(RaceLab lab, string race)
    {
        IReadOnlyList<Racer> racers = lab.Race.Racers;
        string moment = $"{race}, step {lab.Steps}";
        Assert.True(lab.Steps < 60 * 110 * lab.Race.LapCount, $"Somebody does not finish: {moment}.");

        for (int index = 0; index < racers.Count; index++)
        {
            Racer racer = racers[index];

            if (!racer.IsPlayer)
            {
                float height = racer.Car.Body.Position.Y - racer.Road.Place.Middle.Y;
                Assert.True(!racer.Road.IsOnRoad || height < 2f, $"{racer.Name} is {height} m above the road: {moment}.");
                Assert.True(racer.PutBackCount <= 2, $"{racer.Name} is put back all the time: {moment}.");
            }

            for (int other = index + 1; other < racers.Count; other++)
            {
                float overlap = RaceLab.GetOverlap(racer.Car, racers[other].Car);
                Assert.True(
                    overlap < DeepestOverlap, $"{racer.Name} is {overlap} m inside {racers[other].Name}: {moment}.");
            }
        }
    }
}
