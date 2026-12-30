// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>Round numbers and short ways to write a fight, so that tuning a game never breaks these tests.</summary>
internal static class TestFight
{
    /// <summary>With 10 steps in a second, 0.1 seconds are exactly one step.</summary>
    public const int StepsPerSecond = 10;

    public static readonly Vector2 Body = new(1f, 1f);
    public static readonly Vector2 Right = new(1f, 0f);
    public static readonly Vector2 Up = new(0f, 1f);

    public static FighterSettings Settings { get; } = new()
    {
        Health = 10,
        WhenHit = new WhenHit { DazedSeconds = 0.3f, StopsMove = true },
        BeatenSeconds = 0.2f,
    };

    public static Fight Create(Func<Vector2, Vector2, bool>? isLineFree = null)
    {
        return new Fight(StepsPerSecond, isLineFree);
    }

    public static StrikePart Strike(float seconds, FightArea? area = null, int damage = 1)
    {
        return new StrikePart { Seconds = seconds, Area = area ?? new CircleArea { Tiles = 2f }, Damage = damage };
    }

    public static MovesFile Moves(params (string Name, MovePart[] Parts)[] moves)
    {
        return new MovesFile { Moves = moves.ToDictionary(move => move.Name, move => (IReadOnlyList<MovePart>)move.Parts) };
    }

    /// <summary>Goes on by one step, and carries whoever is carried. Nobody walks.</summary>
    /// <returns>Whether the step took place.</returns>
    public static bool Step(this Fight fight)
    {
        if (!fight.BeginStep())
        {
            return false;
        }

        foreach (Fighter fighter in fight.Fighters)
        {
            fighter.MoveTo(fighter.Feet + (fighter.Velocity / StepsPerSecond));
        }

        fight.EndStep();
        return true;
    }

    public static void Step(this Fight fight, int count)
    {
        for (int step = 0; step < count; step++)
        {
            fight.Step();
        }
    }

    public static int Count(this Fight fight, FightEventKind kind)
    {
        int count = 0;

        foreach (FightEvent happened in fight.Events)
        {
            count += happened.Kind == kind ? 1 : 0;
        }

        return count;
    }
}
