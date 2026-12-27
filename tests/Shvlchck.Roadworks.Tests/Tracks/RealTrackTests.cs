// 261227_code
// 261227_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Roads;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadworks.Tests.Tracks;

/// <summary>Drives the real car on the real tracks. The numbers of the car can change without breaking any of this.</summary>
public sealed class RealTrackTests
{
    private const float StepSeconds = 1f / 60f;
    private const int MostStepsPerLap = 60 * 150;

    private static readonly Dictionary<string, Track> Tracks = TestFiles.Game.Tracks.ToDictionary(
        entry => entry.FileName, TestFiles.CreateTrack);

    public static TheoryData<string> TrackNames => [.. TestFiles.Game.Tracks.Select(track => track.FileName)];

    [Fact]
    public void ThereAreThreeTracks()
    {
        Assert.Equal(["Meadow Loop", "Ridge Road", "Old Town"], TestFiles.Game.Tracks.Select(track => track.File.Name));
    }

    /// <summary>Two laps, because the second one begins with speed. It stays on the road, and nobody puts it back.</summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void AnAutomaticDriverFinishesALapOfAboutAMinute(string fileName)
    {
        Track track = Tracks[fileName];
        Drive drive = CreateDrive(track);
        AutoDriver driver = new(track, drive.Car);
        List<double> times = [];

        for (int step = 0; times.Count < 2 && step < MostStepsPerLap * 2; step++)
        {
            drive.Step(driver.Decide(), StepSeconds);
            RoadPosition position = track.Line.FindNearest(drive.Car.Body.Position);
            Assert.True(position.IsOnRoad, $"The car left the road at {position.Place.Middle}.");
            Assert.False(drive.Laps!.HasMissedGate || drive.Laps.IsWrongWay);

            if (drive.Laps.HasFinishedLap)
            {
                times.Add(drive.Laps.LastLapSeconds!.Value);
            }
        }

        Assert.Equal(2, times.Count);
        Assert.All(times, seconds => Assert.InRange(seconds, 40.0, 90.0));
        Assert.Equal(0, drive.PutBackCount);
    }

    /// <summary>
    /// Saves every digit of a lap in <c>artifacts</c>. Comparing the files from Windows and macOS shows whether the tracks and
    /// the driving are the same on both.
    /// </summary>
    [Fact]
    public void AnAutomaticLapIsTheSameEachTimeAndIsSaved()
    {
        List<string> lines = [.. Tracks.Values.SelectMany(DescribeDrive)];
        Assert.Equal(lines, Tracks.Values.SelectMany(DescribeDrive));

        string path = Path.Combine(SavedSchema.FindRepository(), "artifacts", "recorded-runs", "Roadworks-tracks.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, string.Join('\n', lines) + "\n");

        static IEnumerable<string> DescribeDrive(Track track)
        {
            Drive drive = CreateDrive(track);
            AutoDriver driver = new(track, drive.Car);

            for (int second = 1; second <= 30; second++)
            {
                for (int step = 0; step < 60; step++)
                {
                    drive.Step(driver.Decide(), StepSeconds);
                }

                Vector3 position = drive.Car.Body.Position;
                yield return string.Create(CultureInfo.InvariantCulture, $"{track.FileName} second {second} position {position}");
            }
        }
    }

    /// <summary>A road with a hole in the ground is not built at all.</summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void TheGroundFacesUpEverywhere(string fileName)
    {
        Assert.All(Tracks[fileName].Land.Ground, triangle =>
        {
            Vector3 facing = Vector3.Normalize(Vector3.Cross(triangle.Second - triangle.First, triangle.Third - triangle.First));
            Assert.True(facing.Y > 0.3f, $"The ground at {triangle.First} is too steep.");
        });
    }

    /// <summary>
    /// Presses the pedals and steers without any sense for a minute, on every part of each track. No car may fall through the
    /// ground, or through a wall or a building.
    /// </summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void WildDrivingNeverFallsOutOfTheWorld(string fileName)
    {
        Track track = Tracks[fileName];

        Parallel.For(0, 12, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount / 2, 1) }, number =>
        {
            RandomNumbers random = new(number);
            Drive drive = CreateDrive(track);
            Place(drive, track.GetStandingPlace(track.Line.Length * number / 12f));
            CarControls controls = default;

            for (int step = 0; step < 60 * 60; step++)
            {
                if (step % 40 == 0)
                {
                    controls = new CarControls(
                        random.NextInteger(0, 3) == 0 ? 0f : 1f, random.NextInteger(0, 5) == 0 ? 1f : 0f, random.NextInteger(-1, 1));
                }

                drive.Step(controls, StepSeconds);
                Vector3 position = drive.Car.Body.Position;
                Assert.True(position.Y > track.LowestHeight, $"Car {number} is below the ground at {position}.");
                Vector2 flat = new(position.X, position.Z);
                Assert.DoesNotContain(track.Land.Buildings, building => position.Y < 5f && building.Contains(flat));
            }

            Assert.Equal(0, drive.PutBackCount);
        });
    }

    /// <summary>Wherever a car is put back, it stands on its wheels and stays there, also on a slope.</summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void ACarStandsEverywhereOnTheRoad(string fileName)
    {
        Track track = Tracks[fileName];
        Drive drive = CreateDrive(track);

        for (float distance = 0f; distance < track.Line.Length; distance += 50f)
        {
            StandingPlace place = track.GetStandingPlace(distance);
            Place(drive, place);

            for (int step = 0; step < 60; step++)
            {
                drive.Step(default, StepSeconds);
            }

            Vector3 position = drive.Car.Body.Position;
            Assert.Equal(4, drive.Car.WheelsOnGround);
            Assert.True(Vector3.Distance(position, place.Ground) < 1.2f, $"The car went from {place.Ground} to {position}.");
            Assert.True(Vector3.Dot(drive.Car.Forward, track.Line.GetPlace(distance).Forward) > 0.95f);
        }
    }

    /// <summary>Straight across the land from the start to each later checkpoint: no such lap may count.</summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void NoStraightWayAcrossTheLandMakesALap(string fileName)
    {
        Track track = Tracks[fileName];

        for (int gate = 2; gate < track.Gates.Count; gate++)
        {
            LapRun laps = new(track, TestFiles.Game.Rules);
            Vector3 start = track.Start.Ground;
            Vector3 afterLine = track.Line.GetPlace(track.Gates[0].Place.Distance + 5f).Middle;
            Vector3 beforeGate = track.Line.GetPlace(track.Gates[gate].Place.Distance - 5f).Middle;
            Vector3 position = start;
            Go(afterLine);
            Go(beforeGate);

            for (float ahead = 0f; ahead < track.Line.GetWayAhead(track.Gates[gate].Place.Distance, track.Gates[0].Place.Distance) + 20f; ahead += 2f)
            {
                Go(track.Line.GetPlace(track.Gates[gate].Place.Distance + ahead).Middle);
            }

            Assert.True(laps.LapNumber == 1 && laps.HasMissedGate, $"The shortcut to checkpoint {gate} makes a lap.");

            void Go(Vector3 next)
            {
                laps.Step(position, next, Vector3.Normalize(next - position), StepSeconds);
                position = next;
            }
        }
    }

    private static Drive CreateDrive(Track track)
    {
        return new Drive(TestFiles.Game.Car, TestFiles.Game.World, TestFiles.Game.Rules, track);
    }

    private static void Place(Drive drive, StandingPlace place)
    {
        drive.Car.PlaceAt(place.Ground + (Vector3.UnitY * drive.Car.GetStandingHeight()), place.Rotation);
    }
}
