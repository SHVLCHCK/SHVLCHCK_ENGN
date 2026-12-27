// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Colors;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Roadworks.Tests.Tracks;

namespace Shvlchck.Roadworks.Tests.Racing;

/// <summary>A race on a real track without a window.</summary>
internal sealed class RaceLab
{
    public const float StepSeconds = 1f / 60f;

    /// <summary>The real tracks by their files. Building one takes a while, and all races can share it.</summary>
    public static readonly IReadOnlyDictionary<string, Track> Tracks = TestFiles.Game.Tracks.ToDictionary(
        entry => entry.FileName, TestFiles.CreateTrack);

    private readonly AutoDriver player;

    public RaceLab(string fileName, int seed = 1, DriversFile? drivers = null, RaceFile? rules = null)
    {
        Track = Tracks[fileName];
        DriversFile file = drivers ?? TestFiles.Game.Drivers;
        IReadOnlyList<CarColor> colors = TestFiles.Game.Colors.Colors;
        RaceSetup setup = new(
            rules ?? TestFiles.Game.Race, file, CarColors.Share(colors, colors[0], file.Drivers), new RandomNumbers(seed));
        Drive = new Drive(TestFiles.Game.Car, TestFiles.Game.World, TestFiles.Game.Rules, Track, setup);
        player = new AutoDriver(Track, Drive.Car);
    }

    public static TheoryData<string> TrackNames => [.. TestFiles.Game.Tracks.Select(track => track.FileName)];

    public Track Track { get; }

    public Drive Drive { get; }

    public Race Race => Drive.Race!;

    public int Steps { get; private set; }

    /// <summary>What a player does who follows the middle of the road and looks at nobody.</summary>
    public CarControls DecideLikeAPlayer()
    {
        return player.Decide();
    }

    public void Step(in CarControls controls)
    {
        Drive.Step(controls, StepSeconds);
        Steps++;
    }

    public void SkipCountdown()
    {
        while (!Race.HasStarted)
        {
            Step(default);
        }
    }

    /// <summary>How deep a car is inside another one, in meters, or 0 when they do not touch. It compares their bars.</summary>
    public static float GetOverlap(Car first, Car second)
    {
        if (Vector3.Distance(first.Body.Position, second.Body.Position) > 4.5f)
        {
            return 0f;
        }

        float deepest = 0f;

        foreach (BarPlace own in GetBars(first))
        {
            foreach (BarPlace other in GetBars(second))
            {
                deepest = MathF.Max(deepest, own.Radius + other.Radius - GetDistance(own, other));
            }
        }

        return deepest;
    }

    private static IEnumerable<BarPlace> GetBars(Car car)
    {
        return car.Body.Shape.Bars.Select(bar => new BarPlace(
            car.Body.Position + car.Body.GetDirection(bar.Start), car.Body.Position + car.Body.GetDirection(bar.End), bar.Radius));
    }

    /// <summary>The distance between two lines, found by looking at places on the first one closer and closer.</summary>
    private static float GetDistance(in BarPlace first, in BarPlace second)
    {
        (float low, float high) = (0f, 1f);

        for (int look = 0; look < 20; look++)
        {
            float third = (high - low) / 3f;

            if (GetDistance(first, low + third, second) < GetDistance(first, high - third, second))
            {
                high -= third;
            }
            else
            {
                low += third;
            }
        }

        return GetDistance(first, (low + high) / 2f, second);
    }

    private static float GetDistance(in BarPlace first, float share, in BarPlace second)
    {
        Vector3 point = Vector3.Lerp(first.Start, first.End, share);
        Vector3 way = second.End - second.Start;
        float along = Math.Clamp(Vector3.Dot(point - second.Start, way) / way.LengthSquared(), 0f, 1f);
        return Vector3.Distance(point, second.Start + (way * along));
    }

    private readonly record struct BarPlace(Vector3 Start, Vector3 End, float Radius);
}
