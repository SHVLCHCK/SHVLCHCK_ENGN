// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Scenery;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Roadworks.Tests.Roads;

namespace Shvlchck.Roadworks.Tests.Tracks;

/// <summary>Moves a point along the road instead of a car, so that every time and place is known exactly.</summary>
public sealed class LapRunTests
{
    private const float StepSeconds = 0.1f;
    private const float Speed = 20f;
    private const int Gates = 4;

    private static readonly RulesFile Rules = new()
    {
        StartDistance = 10f, CheckpointReach = 3f, WrongWaySpeed = 3f, WrongWaySeconds = 1f,
    };

    private static readonly Track Track = CreateTrack();

    private readonly LapRun laps = new(Track, Rules);
    private Vector3 place = Track.Start.Ground;

    private static float StartLine => Track.Gates[0].Place.Distance;

    /// <summary>The line is in the middle of the sixth step, and one round is not a whole number of steps.</summary>
    [Fact]
    public void ALapIsTimedFromLineToLineAndNotInWholeSteps()
    {
        DriveTo(StartLine - 1f);
        Assert.Equal(0, laps.LapNumber);
        Assert.Equal(0.0, laps.LapSeconds);

        Drive(Track.Line.Length + 5f);

        Assert.Equal(2, laps.LapNumber);
        Assert.Equal(Track.Line.Length / Speed, laps.LastLapSeconds!.Value, 0.002);
        Assert.InRange(laps.LapSeconds, 0.1, 0.3);
    }

    [Fact]
    public void TheEndOfALapIsReportedInOneStepOnly()
    {
        int reports = 0;

        Drive((Track.Line.Length * 3f) + 20f, () => reports += laps.HasFinishedLap ? 1 : 0);

        Assert.Equal(3, reports);
        Assert.Equal(4, laps.LapNumber);
    }

    [Fact]
    public void AShortcutDoesNotCountAndIsReported()
    {
        DriveTo(StartLine + 20f);
        Assert.False(laps.HasMissedGate);

        // Across the grass, past the second and the third checkpoint, and over the line again.
        JumpTo(Track.Gates[3].Place.Distance - 5f);
        Drive(10f);
        Assert.True(laps.HasMissedGate);
        DriveTo(StartLine + 10f);
        Assert.Equal(1, laps.LapNumber);
        Assert.Null(laps.LastLapSeconds);
        Assert.True(laps.HasMissedGate);

        // Going through the missed one makes up for it, and then the lap can end.
        DriveTo(Track.Gates[1].Place.Distance + 5f);
        Assert.False(laps.HasMissedGate);
        DriveTo(StartLine + 10f);
        Assert.Equal(2, laps.LapNumber);
    }

    /// <summary>Whoever takes a shortcut goes back to where it began, so that being put back is never faster than driving.</summary>
    [Fact]
    public void TheWayBackLeadsToWhereTheRoadWasLeft()
    {
        Assert.Null(laps.ReturnDistance);
        DriveTo(StartLine + 20f);
        float left = laps.ReturnDistance!.Value;
        Assert.Equal(StartLine + 20f, left, Speed * StepSeconds);

        JumpTo(Track.Gates[2].Place.Distance + 5f);
        Drive(20f);

        // The first steps toward the grass are still on the road.
        Assert.Equal(left, laps.ReturnDistance!.Value, 5f);
    }

    [Fact]
    public void ThereIsNoLapForGoingBackAndForthOverTheLine()
    {
        DriveTo(StartLine + 10f);

        for (int count = 0; count < 3; count++)
        {
            Drive(-20f);
            Drive(20f);
        }

        Assert.Equal(1, laps.LapNumber);
        Assert.Null(laps.LastLapSeconds);
        Assert.False(laps.HasMissedGate);
    }

    [Fact]
    public void DrivingAgainstTheRoadIsNoticedAfterAWhile()
    {
        DriveTo(StartLine + 100f);

        Drive(-Speed * 0.8f);
        Assert.False(laps.IsWrongWay);
        Drive(-Speed * 0.5f);
        Assert.True(laps.IsWrongWay);
        Drive(Speed * 0.2f);
        Assert.False(laps.IsWrongWay);
    }

    /// <summary>A car that backs away from a wall points the right way and needs no notice.</summary>
    [Fact]
    public void ReversingIsNotTheWrongWay()
    {
        DriveTo(StartLine + 100f);

        Drive(-Speed * 3f, isReversing: true);

        Assert.False(laps.IsWrongWay);
    }

    [Fact]
    public void StartingAgainForgetsTheLapButNotTheLastTime()
    {
        DriveTo(StartLine + 5f);
        Drive(Track.Line.Length + 50f);
        double? last = laps.LastLapSeconds;

        laps.StartAgain();

        Assert.NotNull(last);
        Assert.Equal(last, laps.LastLapSeconds);
        Assert.Equal((0, 0), (laps.LapNumber, laps.NextGate));
        Assert.Equal(0.0, laps.LapSeconds);
        Assert.Null(laps.ReturnDistance);
    }

    [Fact]
    public void AnotherRunOnTheSameTrackCanGoOn()
    {
        DriveTo(StartLine + 200f);
        LapRun other = new(Track, Rules);

        other.TakeOver(laps);

        Assert.Equal((laps.LapNumber, laps.NextGate, laps.LapSeconds), (other.LapNumber, other.NextGate, other.LapSeconds));
        Assert.Equal(laps.ReturnDistance, other.ReturnDistance);
    }

    private static Track CreateTrack()
    {
        TrackFile file = new()
        {
            Name = "Test", Checkpoints = Gates, Start = new TrackStart { After = "a", Meters = 40f }, Road = RoadPlans.Rectangle,
            Scenery = new SceneryPlan { Sky = "plain", Fence = "hedge", Seed = 1 },
        };
        RoadSurface surface = TestFiles.Game.Roads.Surfaces.Values.First();
        RoadsFile roads = new()
        {
            Building = RoadPlans.Settings, Surfaces = RoadPlans.SurfaceNames.ToDictionary(name => name, _ => surface),
        };
        return new Track(new TrackEntry("tracks/test.json", file), roads, Rules, TestFiles.Game.Scenery, TestFiles.Game.Look.Backdrop);
    }

    /// <summary>Goes on along the road to the next time that it reaches a place.</summary>
    private void DriveTo(float distance)
    {
        Drive(Track.Line.GetWayAhead(GetDistance(), distance));
    }

    /// <summary>Goes on along the road. Below 0, it goes against the direction of the road.</summary>
    private void Drive(float way, Action? afterStep = null, bool isReversing = false)
    {
        float start = GetDistance();
        float direction = MathF.Sign(way);

        for (float gone = 0f; gone < MathF.Abs(way);)
        {
            gone = MathF.Min(gone + (Speed * StepSeconds), MathF.Abs(way));
            RoadPlace next = Track.Line.GetPlace(start + (gone * direction));
            Vector3 pointing = isReversing ? next.Forward : next.Forward * direction;
            laps.Step(place, next.Middle, pointing, StepSeconds);
            place = next.Middle;
            afterStep?.Invoke();
        }
    }

    /// <summary>Goes straight across the land in small steps, beside the road.</summary>
    private void JumpTo(float distance)
    {
        Vector3 end = Track.Line.GetPlace(distance).Middle;
        int steps = (int)(Vector3.Distance(place, end) / (Speed * StepSeconds)) + 1;
        Vector3 step = (end - place) / steps;

        for (int count = 0; count < steps; count++)
        {
            laps.Step(place, place + step, Vector3.Normalize(step), StepSeconds);
            place += step;
        }
    }

    private float GetDistance()
    {
        return Track.Line.FindNearest(place).Place.Distance;
    }
}
