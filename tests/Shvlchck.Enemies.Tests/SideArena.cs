// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies.Tests;

/// <summary>A level from the side with a hero who can be put anywhere, and one enemy of each kind, also with attacks.</summary>
internal sealed class SideArena
{
    public const int StepsPerSecond = 60;

    public static readonly Vector2 HeroBody = new(0.6f, 1.8f);

    private static readonly WarnPart Warn = new() { Seconds = 0.6f, StopsAimingBefore = 0.2f };
    private static readonly WhenHit WhenHit = new() { DazedSeconds = 0.3f, StopsMove = true };

    public SideArena(TileMap map, Vector2 hero, int seed = 1, int heroHealth = 5, float safeSeconds = 1f)
    {
        Map = map;
        Fight = new Fight(StepsPerSecond, map.IsLineFree, isSeenFromTheSide: true);
        Enemies = new EnemyGroup(Fight, File, map, new RandomNumbers(seed), StepsPerSecond);
        FighterSettings settings = new()
        {
            Health = heroHealth,
            WhenHit = new WhenHit { DazedSeconds = 0.2f, StopsMove = true, SafeSeconds = safeSeconds },
            BeatenSeconds = 1f,
            JumpsOn = new JumpOnTop { Damage = 1, BounceTilesHigh = 1.4f },
        };
        Hero = Fight.Add(FightSide.Players, settings, Moves, HeroBody, hero, "hero");
    }

    public static MovesFile Moves { get; } = new()
    {
        Moves = new Dictionary<string, IReadOnlyList<MovePart>>
        {
            ["charge"] = [Warn, new DashPart { Seconds = 0.5f, Tiles = 4f, Damage = 1 }, new RestPart { Seconds = 0.5f }],
            ["leap"] = [Warn, new JumpPart { Seconds = 0.6f, TilesHigh = 2f, Tiles = 4f, Damage = 1 }, new RestPart { Seconds = 0.5f }],
            ["spit"] = [Warn, new ShootPart { Seconds = 0.1f, Shot = "seed" }, new RestPart { Seconds = 0.5f }],
            ["throw"] = [new ShootPart { Seconds = 0.2f, Shot = "seed", SpeedShare = 1f }],
        },
        Shots = new Dictionary<string, ShotSettings>
        {
            ["seed"] = new() { TilesPerSecond = 8f, Tiles = 9f, Size = 0.3f, Damage = 1, Push = new FightPush { Tiles = 1f, Seconds = 0.2f } },
        },
    };

    public static EnemiesFile File { get; } = new()
    {
        Moves = Moves,
        MostAttackersAtOnce = 2,
        Enemies = new Dictionary<string, EnemySettings>
        {
            ["walker"] = Create(new EnemyPatrol { TilesPerSecond = 2f, SecondsToTurn = 0.2f }, attack: null),
            ["hopper"] = Create(Hop, attack: null),
            ["flyer"] = Create(Fly, attack: null),
            ["charger"] = Create(new EnemyPatrol { TilesPerSecond = 2f, SecondsToTurn = 0.2f }, "charge"),
            ["leaper"] = Create(Hop, "leap"),
            ["diver"] = Create(Fly, "charge"),
            ["shooter"] = Create(new EnemyStand(), "spit"),
        },
    };

    public TileMap Map { get; }

    public Fight Fight { get; }

    public EnemyGroup Enemies { get; }

    public Fighter Hero { get; }

    private static EnemyHop Hop => new()
    {
        SecondsSitting = 0.5f, SecondsCrouching = 0.2f, TilesHigh = 1.2f, TilesFar = 2f, HopsOneWay = 3, SecondsToTurn = 0.2f,
    };

    private static EnemyFly Fly => new() { TilesToEachSide = 2f, SecondsForRound = 4f, TilesUpAndDown = 0.3f, WavesInRound = 2, SecondsToTurn = 0.3f };

    /// <summary>Goes on by one step. Without a place, the hero stays, or goes where a push carries.</summary>
    public void Step(Vector2? heroFeet = null, bool isOnGround = true)
    {
        if (Fight.BeginStep())
        {
            Enemies.Step(Hero);
            Hero.MoveTo(heroFeet ?? Hero.Feet, isOnGround);
            Fight.EndStep();
        }
    }

    public void StepSeconds(float seconds, Action? afterEach = null)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            Step();
            afterEach?.Invoke();
        }
    }

    public bool IsInWall(Fighter fighter)
    {
        return GroundCheck.IsInsideGround(Map, fighter.Body.X, fighter.Body.Y, fighter.Feet);
    }

    private static EnemySettings Create(EnemyMovement goes, string? attack)
    {
        return new EnemySettings
        {
            Health = 3,
            Box = new BoxSize { TilesWide = 0.8f, TilesHigh = 0.6f },
            Goes = goes,
            Touch = attack is null ? new FightTouch { Damage = 1, Push = new FightPush { Tiles = 1.5f, Seconds = 0.3f } } : null,
            CanBeJumpedOn = true,
            Notices = attack is null ? null : new EnemyNotices { WithinTiles = 6f, GivesUpBeyondTiles = 9f },
            Attacks = attack is null ? null : [new EnemyAttack { Move = attack, WithinTiles = attack == "spit" ? 6f : 4f }],
            SecondsBetweenAttacks = attack is null ? null : new SecondsBetween { Least = 0.2f, Most = 0.8f },
            WhenHit = WhenHit,
            BeatenSeconds = 0.4f,
        };
    }
}
