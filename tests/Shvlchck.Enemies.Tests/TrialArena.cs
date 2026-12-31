// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies.Tests;

/// <summary>The rat, the boar and the toad of the trials against the heroine of the trials.</summary>
internal sealed class TrialArena
{
    public const int StepsPerSecond = 60;

    private static readonly string TrialFolder = Path.Combine(AppContext.BaseDirectory, "Trials", "ready");

    private readonly Walker walker;

    public TrialArena(TileMap map, Vector2 hero, int seed = 1, int health = 5, EnemiesFile? file = null, float safeSeconds = 1.2f)
    {
        Map = map;
        Fight = new Fight(StepsPerSecond, map.IsLineFree);
        Enemies = new EnemyGroup(Fight, file ?? DeepSett, map, new RandomNumbers(seed), StepsPerSecond);
        walker = new Walker(map, Walk, hero, StepsPerSecond);
        FighterSettings settings = new()
        {
            Health = health,
            WhenHit = new WhenHit { DazedSeconds = 0.25f, StopsMove = true, SafeSeconds = safeSeconds },
            BeatenSeconds = 2f,
            RememberSeconds = 0.2f,
        };
        Hero = Fight.Add(FightSide.Players, settings, HeroMoves, new Vector2(Walk.Box.TilesWide, Walk.Box.TilesHigh), hero, "heroine");
    }

    public static EnemiesFile DeepSett { get; } = LoadEnemies("deep-sett");

    public static WalkSettings Walk { get; } = new()
    {
        Box = new BoxSize { TilesWide = 0.625f, TilesHigh = 0.375f },
        TilesPerSecond = 5f,
        SlowShare = 0.4f,
        SecondsToFullSpeed = 0.1f,
        SecondsToStop = 0.07f,
        SecondsToTurn = 0.05f,
        CornerHelp = new CornerHelp { TilesAside = 0.35f, MostLean = 0.3f },
        LeanToTurn = 1.2f,
    };

    public TileMap Map { get; }

    public Fight Fight { get; }

    public EnemyGroup Enemies { get; }

    public Fighter Hero { get; }

    private static MovesFile HeroMoves { get; } = LoadMoves("heroine");

    public static MovesFile LoadMoves(string name)
    {
        using GameData data = GameData.OpenFolder(TrialFolder);
        return MovesFile.Load(data, $"{name}.moves.json");
    }

    public static EnemiesFile LoadEnemies(string name)
    {
        using GameData data = GameData.OpenFolder(TrialFolder);
        return EnemiesFile.Load(data, $"{name}.enemies.json", LoadMoves(name));
    }

    /// <returns>Whether the step took place, or the fight stood still for a moment.</returns>
    public bool Step(HeroWish wish = default)
    {
        if (wish.Way != Vector2.Zero)
        {
            Hero.TurnTo(wish.Way);
        }

        if (wish.Move is string move)
        {
            Hero.Wish(move);
        }

        if (!Fight.BeginStep())
        {
            return false;
        }

        MoveHero(wish.Way);
        Enemies.Step(Hero);
        Fight.EndStep();
        return true;
    }

    public void StepSeconds(float seconds, HeroWish wish = default, Action? afterStep = null)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            Step(wish);
            afterStep?.Invoke();
        }
    }

    /// <returns>How many seconds it took.</returns>
    public float StepUntil(Func<bool> isReached, HeroWish wish = default, float mostSeconds = 30f)
    {
        for (int step = 1; step <= mostSeconds * StepsPerSecond; step++)
        {
            Step(wish);

            if (isReached())
            {
                return (float)step / StepsPerSecond;
            }
        }

        throw new Xunit.Sdk.XunitException($"It did not happen within {mostSeconds} seconds.");
    }

    private void MoveHero(Vector2 way)
    {
        if (Hero.IsCarried)
        {
            walker.Glide(Hero.Velocity, helpsAroundCorners: true);
        }
        else
        {
            walker.StepWithoutTurning(way, Hero.SpeedShare);
        }

        Hero.MoveTo(walker.Feet);
    }
}

/// <summary>What the heroine does in one step.</summary>
/// <param name="Way">Where she goes.</param>
/// <param name="Move">The move that she wants, or null.</param>
internal readonly record struct HeroWish(Vector2 Way, string? Move = null);
