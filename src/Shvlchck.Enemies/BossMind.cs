// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Decides for bosses which move comes next. How they get around is the same as for everybody else.</summary>
/// <param name="random">The random numbers of the game. Only stages that pick by chance use them.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
internal sealed class BossMind(RandomNumbers random, int stepsPerSecond)
{
    /// <summary>Waits for the first stage, when it comes into the fight.</summary>
    public static void Begin(Enemy enemy)
    {
        enemy.StageBegun = -1;
        enemy.NextMove = 0;
    }

    /// <summary>Begins the stage in which the boss is now, if it has not begun yet.</summary>
    /// <param name="enemy">The boss.</param>
    /// <param name="tempo">How fast the whole group is.</param>
    /// <returns>Whether the stage began with a move of its own.</returns>
    public bool BeginStage(Enemy enemy, float tempo)
    {
        int stage = enemy.Fighter.Stage;

        if (enemy.StageBegun == stage)
        {
            return false;
        }

        BossStage settings = enemy.Settings.Stages![stage];
        enemy.StageBegun = stage;
        enemy.NextMove = 0;
        enemy.WasAttacking = false;
        enemy.StepsUntilAttack = CountSteps(settings.SecondsBetweenMoves / tempo);
        enemy.Fighter.SetTempo(tempo * enemy.Settings.GetTempo(stage));

        if (settings.BeginsWith is not string move)
        {
            return false;
        }

        enemy.Fighter.Interrupt(move);
        return true;
    }

    /// <summary>Waits after a move, whoever began it.</summary>
    public void RestAfterMove(Enemy enemy, float tempo)
    {
        if (enemy.WasAttacking)
        {
            enemy.WasAttacking = false;
            enemy.StepsUntilAttack = CountSteps(enemy.Settings.Stages![enemy.StageBegun].SecondsBetweenMoves / tempo);
        }
    }

    /// <summary>Gives the move that comes now, or null when it has to wait.</summary>
    public string? ChooseMove(Enemy enemy, Fighter goal)
    {
        if (enemy.StepsUntilAttack > 0 || goal.IsBeaten)
        {
            return null;
        }

        BossStage stage = enemy.Settings.Stages![enemy.StageBegun];

        if (stage.PicksByChance == true)
        {
            return random.Pick(stage.Moves);
        }

        string move = stage.Moves[enemy.NextMove];
        enemy.NextMove = (enemy.NextMove + 1) % stage.Moves.Count;
        return move;
    }

    private int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }
}
