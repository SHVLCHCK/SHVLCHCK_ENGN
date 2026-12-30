// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies.Tests;

/// <summary>
/// Plays a fight: it goes to the nearest enemy, swings when one is in reach, and rolls out of what a warning shows. It sees only what a player
/// can see, and needs a quarter of a second to answer.
/// </summary>
internal sealed class PracticedPlayer(TrialArena arena)
{
    private const int StepsToReact = 15;
    private const int StepsBetweenRolls = 10;
    private const int StepsBetweenSwings = 6;
    private const float SwingTiles = 1.6f;
    private const float DangerousShotTiles = 1.6f;

    private readonly WayFinder way = new(arena.Map, TrialArena.Walk.Box);
    private readonly Dictionary<int, int> stepsOfAttack = [];
    private int stepsUntilNextPress;

    /// <summary>Decides what to press in the next step.</summary>
    public HeroWish Choose()
    {
        stepsUntilNextPress = Math.Max(0, stepsUntilNextPress - 1);
        Vector2 here = arena.Hero.Middle;
        CountAttacks();

        if (stepsUntilNextPress == 0 && FindDanger(here) is Vector2 danger)
        {
            stepsUntilNextPress = StepsBetweenRolls;
            return new HeroWish(ChooseWayOut(here, danger), "roll");
        }

        Fighter? nearest = arena.Enemies.All.ToArray().Select(enemy => enemy.Fighter).Where(enemy => !enemy.IsBeaten)
            .MinBy(enemy => Vector2.Distance(enemy.Middle, here));

        if (nearest is null)
        {
            return default;
        }

        Vector2 toEnemy = nearest.Middle - here;

        if (toEnemy.Length() < SwingTiles && arena.Map.IsLineFree(here, nearest.Middle))
        {
            bool swings = stepsUntilNextPress == 0;
            stepsUntilNextPress = swings ? StepsBetweenSwings : stepsUntilNextPress;
            return new HeroWish(Vector2.Normalize(toEnemy), swings ? "swing" : null);
        }

        way.SetGoal(nearest.Middle);
        Vector2 next = (way.FindNextFeet(arena.Hero.Feet) ?? arena.Hero.Feet) - arena.Hero.Feet;
        return new HeroWish(next == Vector2.Zero ? next : Vector2.Normalize(next));
    }

    private void CountAttacks()
    {
        foreach (Enemy enemy in arena.Enemies.All)
        {
            bool attacks = enemy.Fighter.Part is WarnPart or DashPart;
            stepsOfAttack[enemy.Fighter.Number] = attacks ? stepsOfAttack.GetValueOrDefault(enemy.Fighter.Number) + 1 : 0;
        }
    }

    /// <summary>Finds the direction of an attack that is about to reach her.</summary>
    private Vector2? FindDanger(Vector2 here)
    {
        foreach (Enemy enemy in arena.Enemies.All)
        {
            Fighter fighter = enemy.Fighter;
            Vector2 toHero = here - fighter.Middle;
            bool comesNow = fighter.Part is DashPart || (fighter.Part is WarnPart warn && (1f - fighter.PartProgress) * warn.Seconds < 0.08f);
            bool isSeen = stepsOfAttack[fighter.Number] > StepsToReact;

            if (enemy.Name != "toad" && isSeen && comesNow && toHero.Length() < 5f && Vector2.Dot(Vector2.Normalize(toHero), fighter.Aim) > 0.7f)
            {
                return fighter.Aim;
            }
        }

        foreach (Shot shot in arena.Fight.Shots)
        {
            Vector2 toHero = here - shot.Place;

            if (toHero.Length() < DangerousShotTiles && Vector2.Dot(Vector2.Normalize(toHero), shot.Direction) > 0.6f)
            {
                return shot.Direction;
            }
        }

        return null;
    }

    /// <summary>Rolls to the side of an attack that has more room.</summary>
    private Vector2 ChooseWayOut(Vector2 here, Vector2 danger)
    {
        Vector2 aside = new(-danger.Y, danger.X);
        return arena.Map.IsLineFree(here, here + (aside * 2f)) ? aside : -aside;
    }
}
