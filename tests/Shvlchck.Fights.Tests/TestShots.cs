// 261230_code
// 261230_documentation
namespace Shvlchck.Fights.Tests;

/// <summary>Moves with shots and clouds that have round numbers.</summary>
internal static class TestShots
{
    /// <summary>It flies one tile in each step.</summary>
    public static ShotSettings Spit { get; } = new() { TilesPerSecond = 10f, Tiles = 5f, Size = 0.4f, Damage = 1 };

    public static CloudSettings Stink { get; } = new() { Tiles = 1.5f, SecondsToGrow = 0.5f, Seconds = 2f, Damage = 1 };

    public static MovesFile Moves(params MovePart[] parts)
    {
        return With(Spit, Stink, parts);
    }

    public static MovesFile With(ShotSettings spit, CloudSettings stink, params MovePart[] parts)
    {
        return TestFight.Moves(("attack", parts)) with
        {
            Shots = new Dictionary<string, ShotSettings> { ["spit"] = spit },
            Clouds = new Dictionary<string, CloudSettings> { ["stink"] = stink },
        };
    }
}
