// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Moves enemies through a level that is seen from the side. Each goes its own way, and nobody makes room or looks for a way.</summary>
internal sealed class SideGroup(Fight fight, EnemyMinds minds, int stepsPerSecond)
{
    /// <summary>Moves everybody for one step.</summary>
    /// <param name="enemies">All of them.</param>
    /// <param name="goal">Whom they can notice.</param>
    public void Step(ReadOnlySpan<Enemy> enemies, Fighter goal)
    {
        foreach (Enemy enemy in enemies)
        {
            if (enemy.HasMind)
            {
                minds.LookAround(enemy, goal);
            }

            Move(enemy, goal);
        }
    }

    private void Move(Enemy enemy, Fighter goal)
    {
        Fighter fighter = enemy.Fighter;
        SideMovement side = enemy.Side!;

        if (fighter.IsBeaten)
        {
            side.Fall();
        }
        else if (fighter.IsCarried)
        {
            side.Carry(fighter.Velocity);
        }
        else if (fighter.IsDazed)
        {
            side.Rest();
        }
        else
        {
            if (enemy.HasMind && enemy.Activity == EnemyActivity.Following)
            {
                minds.AttackFromTheSide(enemy, goal);
            }

            // A move that begins in the next step must begin where the enemy stands now, or its warning would show the wrong place.
            side.Step(fighter.WishedMove is null ? fighter.SpeedShare : 0f);
        }

        if (fighter.Move is null && fighter.WishedMove is null)
        {
            fighter.TurnTo(new Vector2(side.FacesRight ? 1f : -1f, 0f));
        }

        fighter.MoveTo(side.Feet, side.IsHeld);
        enemy.Velocity = (fighter.Feet - fighter.PreviousFeet) * stepsPerSecond;

        // Nothing holds anybody below the level, so they would fall forever.
        if (fighter.Feet.Y < -fighter.Body.Y)
        {
            fight.Remove(fighter);
        }
    }
}
