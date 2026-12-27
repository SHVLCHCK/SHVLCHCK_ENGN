// 261227_code
// 261227_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadworks.Tests.Racing;

/// <summary>The rules of a race, and what its drivers do in special moments. Whole races are in <see cref="ManyRacesTests"/>.</summary>
public sealed class RaceTests
{
    private const string MeadowLoop = "tracks/meadow-loop.json";
    private const string OldTown = "tracks/old-town.json";

    private static readonly RaceFile OneLap = TestFiles.Game.Race with { Laps = 1 };

    [Fact]
    public void TheCarsStandBehindEachOtherInTheOrderOfTheFiles()
    {
        RaceLab lab = new(MeadowLoop, rules: OneLap with { PlayerStartPlace = 2 });

        string[] names = [.. TestFiles.Game.Drivers.Drivers.Select(driver => driver.Name)];
        Assert.Equal([names[0], "You", names[1], names[2]], lab.Race.Order.Select(racer => racer.Name));
        float[] distances = [.. lab.Race.Order.Select(racer => lab.Track.StartDistance - racer.Road.Place.Distance)];
        Assert.All(distances.Index(), row => Assert.Equal(row.Index * OneLap.StartGap, row.Item, 0.1f));
        Assert.All(lab.Race.Order.Index(), row => Assert.Equal(row.Index % 2 == 0 ? -1.9f : 1.9f, row.Item.Road.ToRight, 0.05f));
    }

    [Fact]
    public void ACarThatGetsAheadHasABetterPlaceAndAFinishedOneKeepsIt()
    {
        RaceLab lab = new(MeadowLoop, rules: OneLap);
        lab.SkipCountdown();
        lab.Race.Player.PutAt(lab.Track.GetStandingPlace(lab.Track.StartDistance + 5f, 5f));

        lab.Step(default);
        Assert.Equal(1, lab.Race.GetPlaceOf(lab.Race.Player));

        // The three others drive past.
        for (int step = 0; step < 60 * 90; step++)
        {
            lab.Step(default);
        }

        Assert.Equal(4, lab.Race.GetPlaceOf(lab.Race.Player));
        Racer winner = lab.Race.Order[0];
        Assert.Equal(lab.Race.Racers.Min(racer => racer.FinishSeconds), winner.FinishSeconds);
        Assert.Equal(winner.Laps.LineSeconds, winner.FinishSeconds!.Value, 0.0001);
    }

    /// <summary>The exact moment at the line counts, and not the step in which it was.</summary>
    [Fact]
    public void TheTimeOfARaceIsFromTheStartToTheLine()
    {
        Racer racer = RunUntilFirstFinish(new RaceLab(MeadowLoop, rules: OneLap));

        double beforeTheLine = racer.FinishSeconds!.Value - racer.Laps.LastLapSeconds!.Value;
        Assert.InRange(beforeTheLine, 1.0, 5.0);
        Assert.Equal(2, racer.Laps.LapNumber);
    }

    [Fact]
    public void ACarIsPutBackWhereNoOtherCarStands()
    {
        RaceLab lab = new(MeadowLoop, rules: OneLap);
        lab.SkipCountdown();
        Racer standing = lab.Race.Racers[1];
        standing.PutAt(lab.Track.GetStandingPlace(lab.Track.StartDistance));

        lab.Drive.PutBack();

        float gap = Vector3.Distance(standing.Car.Body.Position, lab.Drive.Car.Body.Position);
        Assert.InRange(gap, OneLap.PutBackGap - 0.5f, OneLap.PutBackGap * 3.5f);
        Assert.Equal(1, lab.Drive.PutBackCount);
        Assert.Equal(0f, lab.Race.Player.Road.ToRight, 0.05f);
    }

    /// <summary>Pushed onto the grass, turned around or in front of a wall: a driver comes back without being put back.</summary>
    [Theory]
    [InlineData(MeadowLoop, 11f, 0f)]
    [InlineData(MeadowLoop, -11f, 90f)]
    [InlineData(MeadowLoop, 0f, 180f)]
    [InlineData(OldTown, 2.5f, -90f)]
    [InlineData(OldTown, -2.5f, 90f)]
    public void ADriverComesBackAfterAMistake(string fileName, float toRight, float degreesToLeft)
    {
        RaceLab lab = new(fileName, rules: OneLap);
        lab.SkipCountdown();
        Racer racer = lab.Race.Racers[^1];
        StandingPlace place = lab.Track.GetStandingPlace(lab.Track.StartDistance - 60f, toRight);
        Quaternion turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(degreesToLeft));
        racer.PutAt(new StandingPlace(place.Ground + (Vector3.UnitY * 0.3f), place.Rotation * turned));

        for (int step = 0; step < 60 * 15; step++)
        {
            lab.Step(default);
        }

        Assert.Equal(0, racer.PutBackCount);
        Assert.True(racer.Road.IsOnRoad, $"The car is {racer.Road.ToRight} m beside the middle.");
        Assert.True(racer.Laps.Progress > 50f, $"The car came only {racer.Laps.Progress} m far.");
    }

    /// <summary>On its roof and beside a fence is where no driving helps.</summary>
    [Fact]
    public void ADriverWhoCannotGetOnIsPutBack()
    {
        RaceLab lab = new(MeadowLoop, rules: OneLap);
        lab.SkipCountdown();
        Racer racer = lab.Race.Racers[1];
        RoadPlace road = lab.Track.Line.GetPlace(lab.Track.StartDistance);

        for (int step = 0; step < 60 * 9 && racer.PutBackCount == 0; step++)
        {
            racer.Car.Body.PlaceAt(road.Middle + (road.ToRight * 20f) + (Vector3.UnitY * 2f), Quaternion.Identity);
            lab.Step(default);
        }

        Assert.Equal(1, racer.PutBackCount);
        Assert.True(racer.Road.IsOnRoad);
    }

    /// <summary>The fastest hit that the drivers can make: with full speed into a car that stands.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(1.1f)]
    public void AHardHitPushesBothCarsButNoneFliesOff(float toRight)
    {
        RaceLab lab = new(MeadowLoop, rules: OneLap);
        lab.SkipCountdown();
        Racer standing = lab.Race.Racers[1];
        Racer fast = lab.Race.Player;

        // The two others are far away.
        lab.Race.Racers[2].PutAt(lab.Track.GetStandingPlace(lab.Track.StartDistance + 600f));
        lab.Race.Racers[3].PutAt(lab.Track.GetStandingPlace(lab.Track.StartDistance + 700f));
        standing.PutAt(lab.Track.GetStandingPlace(lab.Track.StartDistance));
        fast.PutAt(lab.Track.GetStandingPlace(lab.Track.StartDistance - 12f, toRight));
        fast.Car.Body.Velocity = fast.Car.Forward * 42f;
        float highest = 0f;
        float deepest = 0f;

        for (int step = 0; step < 120; step++)
        {
            lab.Step(new CarControls(1f, 0f, 0f));
            deepest = MathF.Max(deepest, RaceLab.GetOverlap(standing.Car, fast.Car));

            foreach (Racer racer in new[] { standing, fast })
            {
                highest = MathF.Max(highest, racer.Car.Body.Position.Y - racer.Road.Place.Middle.Y);
                Assert.True(racer.Car.Body.Velocity.Length() < 45f, $"{racer.Name} has the velocity {racer.Car.Body.Velocity}.");
                Assert.True(racer.Car.Body.GetDirection(Vector3.UnitY).Y > 0.5f, $"{racer.Name} turns over in step {step}.");
            }
        }

        Assert.True(standing.Car.Body.Velocity.Length() > 10f, "The standing car was not pushed.");
        Assert.True(highest < 2f, $"A car was {highest} m high.");
        Assert.True(deepest < 0.05f, $"The cars were {deepest} m inside each other.");
    }

    [Fact]
    public void CatchUpIsOffAndMakesTheLeadersWaitOnlyWhenItIsOn()
    {
        DriversFile drivers = TestFiles.Game.Drivers;
        Assert.False(drivers.CatchUp.IsOn);

        // The player stands at the start, so all others are ahead.
        double usual = RunUntilFirstFinish(new RaceLab(MeadowLoop, rules: OneLap)).FinishSeconds!.Value;
        double waiting = RunUntilFirstFinish(new RaceLab(
            MeadowLoop, drivers: drivers with { CatchUp = drivers.CatchUp with { IsOn = true } }, rules: OneLap)).FinishSeconds!.Value;

        Assert.InRange(waiting - usual, 1.0, usual * 0.15);
    }

    /// <summary>What the file says about each value: more is faster.</summary>
    [Fact]
    public void EachAbilityMakesADriverFaster()
    {
        Track track = RaceLab.Tracks[OldTown];
        DriverSettings driver = TestFiles.Game.Drivers.Drivers[0];
        float usual = GetPlannedSeconds(driver);

        Assert.True(GetPlannedSeconds(driver with { Cornering = driver.Cornering * 1.2f }) < usual - 1f);
        Assert.True(GetPlannedSeconds(driver with { Braking = driver.Braking * 1.2f }) < usual - 0.3f);
        Assert.True(GetPlannedSeconds(driver with { TopSpeed = driver.TopSpeed * 0.6f }) > usual + 0.3f);

        float GetPlannedSeconds(DriverSettings settings)
        {
            SpeedPlan plan = new(track, settings);
            return track.Line.Places.Sum(place => track.Line.PieceLength / plan.GetSpeedAt(place.Distance));
        }
    }

    /// <summary>A plan is worth nothing when the car cannot slow down as fast as it says.</summary>
    [Theory]
    [MemberData(nameof(RaceLab.TrackNames), MemberType = typeof(RaceLab))]
    public void APlanNeverBrakesHarderThanTheDriver(string fileName)
    {
        Track track = RaceLab.Tracks[fileName];

        foreach (DriverSettings driver in TestFiles.Game.Drivers.Drivers)
        {
            SpeedPlan plan = new(track, driver);

            foreach (RoadPlace place in track.Line.Places)
            {
                float speed = plan.GetSpeedAt(place.Distance);
                float next = plan.GetSpeedAt(place.Distance + track.Line.PieceLength);
                float slowing = ((speed * speed) - (next * next)) / (2f * track.Line.PieceLength);
                Assert.True(slowing <= driver.Braking + 0.05f, $"{slowing} at {place.Distance} m.");
                Assert.InRange(speed, 3f, driver.TopSpeed);
            }
        }
    }

    /// <summary>Reading the files again in the middle of a race makes a new drive. Nobody may let go of the steering wheel then.</summary>
    [Fact]
    public void AfterReadingTheFilesAgainTheDriversGoOnAtOnce()
    {
        RaceLab lab = new(OldTown);
        lab.SkipCountdown();

        for (int step = 0; step < 600; step++)
        {
            lab.Step(lab.DecideLikeAPlayer());
        }

        RaceLab next = new(OldTown);
        next.Drive.TakeOver(lab.Drive);
        CarControls[] controls = new CarControls[next.Race.Racers.Count];
        next.Race.Decide(default, controls, RaceLab.StepSeconds);

        Assert.True(next.Race.HasStarted);
        Assert.All(controls.Skip(1), control => Assert.NotEqual(default, control));
        Assert.Equal(lab.Race.Order.Select(racer => racer.Name), next.Race.Order.Select(racer => racer.Name));
    }

    /// <summary>
    /// Saves every digit of a race in <c>artifacts</c>. Comparing the files from Windows and macOS shows whether a race is the same on
    /// both. Another seed gives another race.
    /// </summary>
    [Fact]
    public void TheSameSeedGivesTheSameRaceAndItIsSaved()
    {
        string[] first = [];
        string[] second = [];
        string[] other = [];
        Parallel.Invoke(() => first = Describe(7), () => second = Describe(7), () => other = Describe(8));

        Assert.Equal(first, second);
        Assert.NotEqual(first[^1], other[^1]);
        string path = Path.Combine(SavedSchema.FindRepository(), "artifacts", "recorded-runs", "Roadworks-race.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, string.Join('\n', first) + "\n");

        static string[] Describe(int seed)
        {
            RaceLab lab = new(OldTown, seed);
            List<string> lines = [];

            for (int second = 1; second <= 30; second++)
            {
                for (int step = 0; step < 60; step++)
                {
                    lab.Step(lab.DecideLikeAPlayer());
                }

                lines.AddRange(lab.Race.Racers.Select(racer => string.Create(
                    CultureInfo.InvariantCulture, $"second {second} {racer.Name} position {racer.Car.Body.Position}")));
            }

            return [.. lines];
        }
    }

    /// <summary>A few lists grow when a car touches more than ever before. In all other steps, nothing is thrown away.</summary>
    [Fact]
    public void AStepOfARaceMakesNoGarbage()
    {
        RaceLab lab = new(MeadowLoop);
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

    private static Racer RunUntilFirstFinish(RaceLab lab)
    {
        while (lab.Steps < 60 * 120 && !lab.Race.Order[0].HasFinished)
        {
            lab.Step(default);
        }

        return lab.Race.Order[0];
    }
}
