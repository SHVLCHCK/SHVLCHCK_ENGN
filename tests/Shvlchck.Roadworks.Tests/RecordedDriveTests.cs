// 261227_code
// 261227_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Physics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Plays a recorded drive, and writes down exactly how it went.</summary>
/// <remarks>
/// The recording has its own copies of the car, the world and the area, in <c>Recordings/data</c>, so new numbers for the real
/// game do not break these tests. Changing the physics or the car model does. When the change is right, correct the expected end.
/// </remarks>
public sealed class RecordedDriveTests
{
    private const int StepsPerLine = 60;

    /// <summary>Where the drive ended when it was recorded.</summary>
    private static readonly Vector3 ExpectedEnd = new(17.8221f, 0.615f, -104.3505f);

    /// <summary>
    /// It allows a small difference, because nobody knows yet whether every computer calculates the same last digit.
    /// </summary>
    [Fact]
    public void TheDriveEndsWhereItDidWhenItWasRecorded()
    {
        using RecordedDrive drive = new();

        drive.Play();

        Vector3 end = drive.Car.Body.Position;
        Assert.True(Vector3.Distance(ExpectedEnd, end) < 0.01f, $"The car is at {end}.");
    }

    [Fact]
    public void EveryStepIsExactlyTheSameEachTime()
    {
        using RecordedDrive first = new();
        using RecordedDrive second = new();

        Assert.Equal(first.Play(), second.Play());
    }

    /// <summary>
    /// Saves every digit of the drive in <c>artifacts</c>. Comparing the file from Windows with the one from macOS shows
    /// whether driving is the same on both.
    /// </summary>
    [Fact]
    public void TheExactDriveIsSavedForComparingComputers()
    {
        using RecordedDrive drive = new();
        List<string> steps = drive.Play();
        string path = Path.Combine(SavedSchema.FindRepository(), "artifacts", "recorded-runs", "Roadworks.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // The last line is the end, and the ones before it help to find where two computers begin to differ.
        List<string> lines = [.. steps.Where((_, step) => step % StepsPerLine == 0), steps[^1]];
        File.WriteAllText(path, string.Join('\n', lines) + "\n");

        Assert.StartsWith($"step {steps.Count} ", File.ReadLines(path).Last());
    }

    /// <summary>A recording that misses a part of the area says nothing about it.</summary>
    [Fact]
    public void TheDriveMeetsEverythingInTheArea()
    {
        using RecordedDrive drive = new();
        HashSet<string> met = [];

        drive.Play(car =>
        {
            Vector3 place = car.Body.Position;
            AddIf(car.WheelsOnGround == 0, "air");
            AddIf(car.Wheels.Any(wheel => wheel.Ground?.Friction < 1f), "rough ground");
            AddIf(car.Body.Contacts.Any(contact => MathF.Abs(contact.Normal.Y) < 0.1f), "wall");
            AddIf(car.ForwardSpeed < -2f, "backward");
            AddIf(car.WheelsOnGround == 4 && place.Y > 2f && place.X > 0f, "banked curve");
            AddIf(car.WheelsOnGround == 4 && place.Y > 2f && place.X < -30f, "hill");
            AddIf(car.Wheels.Any(wheel => wheel.Slip > 0.2f) && car.ForwardSpeed > 10f, "slide");
        });

        Assert.Equal(["air", "backward", "banked curve", "hill", "rough ground", "slide", "wall"], met.Order());

        void AddIf(bool isMet, string name)
        {
            if (isMet)
            {
                met.Add(name);
            }
        }
    }

    /// <summary>The game with the recorded data, without a window.</summary>
    private sealed class RecordedDrive : IDisposable
    {
        private readonly GameData data = GameData.OpenFolder(Path.Combine(TestFiles.RecordingsFolder, "data"));
        private readonly HeadlessGame<RoadworksGame> game;

        public RecordedDrive()
        {
            game = HeadlessGame.Start(start => new RoadworksGame(start), data: data);

            // The data has no track, so the test area is the first line for a time trial. The recording begins after this.
            game.Play(MenuScripts.OpenTimeTrialTracks + "\nhold menu-select for 1 step");
        }

        public Car Car => game.Game.Drive.Car;

        public void Dispose()
        {
            game.Dispose();
            data.Dispose();
        }

        /// <returns>The car after each step, with all digits.</returns>
        public List<string> Play(Action<Car>? afterStep = null)
        {
            List<string> steps = [];
            game.Play(File.ReadAllText(Path.Combine(TestFiles.RecordingsFolder, "around-the-area.txt")), afterStep: () =>
            {
                steps.Add(Describe(steps.Count + 1, Car.Body));
                afterStep?.Invoke(Car);
            });
            return steps;
        }
    }

    /// <summary>.NET writes as many digits as are needed to get exactly the same number back.</summary>
    private static string Describe(int step, Body body)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"step {step} position {body.Position} rotation {body.Rotation} velocity {body.Velocity} spin {body.Spin}");
    }
}
