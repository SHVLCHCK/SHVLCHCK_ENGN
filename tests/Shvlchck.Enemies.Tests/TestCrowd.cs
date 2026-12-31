// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies.Tests;

/// <summary>A hero who can be moved anywhere, and a crowd of rats, with round numbers.</summary>
internal sealed class TestCrowd
{
    public const int StepsPerSecond = 60;

    public static readonly Vector2 HeroBody = new(0.6f, 0.4f);

    public TestCrowd(TileMap? map, Vector2 hero, int seed = 1)
    {
        Map = map;
        Fight = new Fight(StepsPerSecond, map is null ? null : map.IsLineFree);
        Enemies = new EnemyGroup(Fight, File, map, new RandomNumbers(seed), StepsPerSecond);
        Hero = Fight.Add(FightSide.Players, HeroSettings, HeroMoves, HeroBody, hero);
    }

    public static EnemiesFile File { get; } = new()
    {
        MakesRoom = new MakingRoom { TilesApart = 0.1f, TilesPerSecond = 2.5f },
        Enemies = new Dictionary<string, EnemySettings>
        {
            ["rat"] = CreateSettings(new BoxSize { TilesWide = 0.6f, TilesHigh = 0.4f }, tilesPerSecond: 4f, varies: 0.1f),
            ["boar"] = CreateSettings(new BoxSize { TilesWide = 0.95f, TilesHigh = 0.6f }, tilesPerSecond: 3f, varies: null),
        },
    };

    public TileMap? Map { get; }

    public Fight Fight { get; }

    public EnemyGroup Enemies { get; }

    public Fighter Hero { get; }

    private static MovesFile HeroMoves { get; } = new()
    {
        Moves = new Dictionary<string, IReadOnlyList<MovePart>>
        {
            ["swing"] =
            [
                new StrikePart
                {
                    Seconds = 0.1f, Damage = 1, Area = new CircleArea { Tiles = 1.5f }, Push = new FightPush { Tiles = 1.5f, Seconds = 0.2f },
                },
            ],
        },
    };

    private static FighterSettings HeroSettings { get; } = new()
    {
        Health = 5, WhenHit = new WhenHit { DazedSeconds = 0.2f, StopsMove = true }, BeatenSeconds = 1f,
    };

    public void Step()
    {
        if (Fight.BeginStep())
        {
            Enemies.Step(Hero);
            Fight.EndStep();
        }
    }

    public void StepSeconds(float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            Step();
        }
    }

    /// <summary>Puts enemies beside each other in rows, one in each free tile, until there are enough.</summary>
    public void Fill(int count, int firstColumn, int firstRow, int columns)
    {
        for (int index = 0; count > 0; index++)
        {
            (int column, int row) = (firstColumn + (index % columns), firstRow + (index / columns));

            if (Map?.GetShape(column, row) is null or TileShape.Empty)
            {
                Enemies.Add("rat", new Vector2(column + 0.5f, row + 0.3f));
                count--;
            }
        }
    }

    public float GetDistance(Enemy enemy)
    {
        return Vector2.Distance(enemy.Fighter.Middle, Hero.Middle);
    }

    private static EnemySettings CreateSettings(BoxSize box, float tilesPerSecond, float? varies)
    {
        return new EnemySettings
        {
            Health = 2,
            Box = box,
            Goes = new EnemyWalk { TilesPerSecond = tilesPerSecond, Varies = varies, SecondsToFullSpeed = 0.1f },
            WhenHit = new WhenHit { DazedSeconds = 0.4f, StopsMove = true },
            BeatenSeconds = 0.3f,
        };
    }
}
