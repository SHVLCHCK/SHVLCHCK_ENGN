// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Traps.Tests;

/// <summary>A small fight with a digger and rats, with round numbers, so that tuning a game never breaks these tests.</summary>
internal sealed class TestTraps
{
    public const int StepsPerSecond = 60;
    public const string Trapped = "trapped";

    public TestTraps(TileMap map, Vector2 digger, DugHoleSettings? settings = null)
    {
        Map = map;
        Fight = new Fight(StepsPerSecond, map.IsLineFree);
        Enemies = new EnemyGroup(Fight, File, map, new RandomNumbers(1), StepsPerSecond);
        Digger = Fight.Add(FightSide.Players, Settings, null, new Vector2(0.4f), digger);
        Digger.TurnTo(Vector2.UnitX);
        Holes = new DugHoles(settings ?? Holds, map, 1f / StepsPerSecond);
    }

    public static DugHoleSettings Holds { get; } = new()
    {
        Begins = Trapped, TilesInFront = 1f, TilesWide = 1f, MostAtOnce = 2, MostHeld = 1, Seconds = 2f,
    };

    public static FighterSettings Settings { get; } = new()
    {
        Health = 5, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 0.2f,
    };

    public static MovesFile Moves { get; } = new()
    {
        Moves = new Dictionary<string, IReadOnlyList<MovePart>> { [Trapped] = [new RestPart { Seconds = 1f }] },
    };

    public TileMap Map { get; }

    public Fight Fight { get; }

    public EnemyGroup Enemies { get; }

    public Fighter Digger { get; }

    public DugHoles Holes { get; }

    private static EnemiesFile File { get; } = new()
    {
        MakesRoom = new MakingRoom { TilesApart = 0.1f, TilesPerSecond = 1f },
        Enemies = new Dictionary<string, EnemySettings> { ["rat"] = CreateRat([Trapped]), ["bird"] = CreateRat(null) },
        Moves = Moves,
    };

    /// <summary>Lets time go on. The enemies stand still, because no hero is near.</summary>
    public void Step(float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            Fight.BeginStep();
            Holes.Step(Enemies.All);
            Fight.EndStep();
        }
    }

    private static EnemySettings CreateRat(IReadOnlyList<string>? gameBegins)
    {
        return new EnemySettings
        {
            Health = 2,
            Box = new BoxSize { TilesWide = 0.4f, TilesHigh = 0.4f },
            Goes = new EnemyWalk { TilesPerSecond = 1f, SecondsToFullSpeed = 0.1f },
            WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false },
            BeatenSeconds = 0.2f,
            GameBegins = gameBegins,
        };
    }
}
