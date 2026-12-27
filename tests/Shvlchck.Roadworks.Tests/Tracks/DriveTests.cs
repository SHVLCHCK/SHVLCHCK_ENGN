// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Tracks;

namespace Shvlchck.Roadworks.Tests.Tracks;

/// <summary>What happens to the car and the lap when it is put back, or when the track changes.</summary>
public sealed class DriveTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly TrackEntry Entry = TestFiles.Game.Tracks[0];
    private readonly Drive drive = CreateDrive(Entry);

    [Fact]
    public void TheCarStartsBehindTheLineInTheDirectionOfDriving()
    {
        Track track = (Track)drive.Place;
        RoadPosition position = track.Line.FindNearest(drive.Car.Body.Position);

        Assert.Equal(
            TestFiles.Game.Rules.StartDistance,
            track.Line.GetWayAhead(position.Place.Distance, track.Gates[0].Place.Distance),
            0.1f);
        Assert.True(Vector3.Dot(drive.Car.Forward, position.Place.Forward) > 0.99f);
    }

    /// <summary>Before the line there is no lap, so the car goes to the start. In a lap it goes to where it left the road.</summary>
    [Fact]
    public void TheCarIsPutBackToWhereItLeftTheRoadWhileTheClockGoesOn()
    {
        Vector3 start = drive.Car.Body.Position;
        Run(30, new CarControls(1f, 0f, 0f));
        drive.PutBack();
        Assert.Equal(start, drive.Car.Body.Position);

        Run(300, new CarControls(1f, 0f, 0f));
        Run(150, new CarControls(1f, 0f, 1f));
        Track track = (Track)drive.Place;
        Assert.False(track.Line.FindNearest(drive.Car.Body.Position).IsOnRoad);
        double seconds = drive.Laps!.LapSeconds;

        drive.PutBack();

        RoadPosition position = track.Line.FindNearest(drive.Car.Body.Position);
        Assert.Equal(0f, position.ToRight, 0.05f);
        Assert.Equal(drive.Laps.ReturnDistance!.Value, position.Place.Distance, 0.1f);
        Assert.Equal(0f, drive.Car.ForwardSpeed);
        Assert.Equal((1, seconds), (drive.Laps.LapNumber, drive.Laps.LapSeconds));
        Assert.Equal(2, drive.PutBackCount);
    }

    [Fact]
    public void StartingAgainBeginsANewLap()
    {
        Vector3 start = drive.Car.Body.Position;
        Run(300, new CarControls(1f, 0f, 0f));

        drive.StartAgain();

        Assert.Equal(start, drive.Car.Body.Position);
        Assert.Equal(0, drive.Laps!.LapNumber);
    }

    [Fact]
    public void ADriveOnTheSameTrackGoesOnWithItsLap()
    {
        Run(300, new CarControls(1f, 0f, 0f));
        Drive next = CreateDrive(Entry);

        next.TakeOver(drive);

        Assert.Equal(drive.Car.Body.Position, next.Car.Body.Position);
        Assert.Equal(drive.Car.Body.Velocity, next.Car.Body.Velocity);
        Assert.Equal(drive.Laps!.LapSeconds, next.Laps!.LapSeconds);
    }

    [Fact]
    public void WhenACornerWasMovedTheCarGoesToTheNewRoad()
    {
        Run(200, new CarControls(1f, 0f, 0f));
        RoadPlan road = Entry.File.Road;
        RoadPlan movedRoad = road with { Points = [.. road.Points.Select(point => point with { X = point.X + 30f })] };
        Drive next = CreateDrive(Entry with { File = Entry.File with { Road = movedRoad } });

        next.TakeOver(drive);

        Assert.Equal(0f, ((Track)next.Place).Line.FindNearest(next.Car.Body.Position).ToRight, 0.05f);
        Assert.True(Vector3.Distance(drive.Car.Body.Position, next.Car.Body.Position) < 45f);
        Assert.Equal(0, next.Laps!.LapNumber);
    }

    [Fact]
    public void AStepOnATrackMakesNoGarbage()
    {
        Run(600, new CarControls(1f, 0f, 0.1f));
        drive.StartAgain();
        long before = GC.GetAllocatedBytesForCurrentThread();

        Run(600, new CarControls(1f, 0f, 0.1f));

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static Drive CreateDrive(TrackEntry entry)
    {
        return new Drive(
            TestFiles.Game.Car,
            TestFiles.Game.World,
            TestFiles.Game.Rules,
            new Track(entry, TestFiles.Game.Roads, TestFiles.Game.Rules));
    }

    private void Run(int steps, CarControls controls)
    {
        for (int step = 0; step < steps; step++)
        {
            drive.Step(controls, StepSeconds);
        }
    }
}
