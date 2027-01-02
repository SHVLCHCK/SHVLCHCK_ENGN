// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Roads;

namespace Shvlchck.Races.Tests;

/// <summary>A race on one of the tracks, without a window.</summary>
internal sealed class RaceLab
{
    public const float StepSeconds = 1f / 60f;

    public RaceLab(string track, string level = "medium", int seed = 1, RaceSettings? settings = null)
    {
        Settings = settings ?? UsualSettings;
        TestTrack chosen = TestTrack.All[track];
        Race = new Race(Settings, level, chosen.Track, Car, chosen.CreateWorld(), new RandomNumbers(seed));
    }

    public static RaceSettings UsualSettings { get; } = Read(data => RaceSettings.Load(data, "race.json"));

    public static CarSettings Car { get; } = Read(data => CarSettings.Load(data, "car.json"));

    public RaceSettings Settings { get; }

    public Race Race { get; }

    public RaceTrack Track => Race.Track;

    public int Steps { get; private set; }

    public static RaceSettings WithRules(Func<RaceRules, RaceRules> change)
    {
        return UsualSettings with { Rules = change(UsualSettings.Rules) };
    }

    public void Run(int steps, CarControls controls = default)
    {
        for (int step = 0; step < steps; step++)
        {
            Step(controls);
        }
    }

    public void Step(in CarControls controls)
    {
        Race.Step(controls, StepSeconds);
        Steps++;
    }

    public void SkipCountdown()
    {
        while (Race.State == RaceState.Countdown)
        {
            Step(default);
        }
    }

    public void RunUntilTheWinner()
    {
        while (!Race.Order[0].HasFinished)
        {
            Assert.True(Steps < 60 * 180, "Nobody finishes.");
            Step(default);
        }
    }

    /// <summary>Goes on until the race is over, and fails when that takes far too long.</summary>
    public void RunToTheEnd(Func<CarControls>? decide = null)
    {
        while (Race.State != RaceState.Over)
        {
            Assert.True(Steps < 60 * 180 * Race.LapCount, "The race does not end.");
            Step(decide?.Invoke() ?? default);
        }
    }

    /// <summary>What a player does who follows the middle of the road quickly, and looks at nobody.</summary>
    public CarControls FollowTheRoad()
    {
        Racer player = Race.Player;
        RoadPosition place = player.PlaceOnRoad;
        RoadPlace goal = Track.Line.GetPlace(place.Place.Distance + 8f + (player.Car.ForwardSpeed * 0.3f));
        Vector3 way = FlatWays.Flatten(goal.Center - player.Car.Body.Position, goal.Forward);
        float toRight = FlatWays.GetShare(way, FlatWays.GetRight(player.Car.Forward));
        return new CarControls(player.Car.ForwardSpeed < 17f ? 1f : 0f, 0f, Math.Clamp(toRight * 3f, -1f, 1f));
    }

    private static T Read<T>(Func<GameData, T> read)
    {
        using GameData data = GameData.OpenFolder(TestTrack.DataFolder);
        return read(data);
    }
}
