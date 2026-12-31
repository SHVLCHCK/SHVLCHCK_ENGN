// 261230_code
// 261230_documentation
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Finds mistakes in the stages of bosses, and in the moves that the game begins.</summary>
internal static class BossCheck
{
    public static IEnumerable<(string Path, string Message)> FindMistakes(EnemiesFile file)
    {
        return file.Enemies.SelectMany(enemy => FindMistakes(file, enemy.Value).Select(mistake =>
            ($"enemies.{enemy.Key}{(mistake.Path.Length == 0 ? "" : ".")}{mistake.Path}", mistake.Message)));
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(EnemiesFile file, EnemySettings enemy)
    {
        return enemy.Stages is null ? FindMistakesWithoutStages(enemy) : FindMistakesOfBoss(enemy, enemy.Stages, file.Moves);
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesWithoutStages(EnemySettings enemy)
    {
        if (enemy.Health is null)
        {
            yield return ("", "It has no health. Add 'health', or 'stages' for a boss.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfBoss(
        EnemySettings enemy, IReadOnlyList<BossStage> stages, MovesFile? moves)
    {
        if (stages.Count == 0)
        {
            yield return ("stages", "There is no stage. Add at least one, or remove 'stages' and add 'health'.");
        }

        if (enemy.Health is not null)
        {
            yield return ("health", "A boss has the health of its 'stages', so this one does nothing. Remove it.");
        }

        if (enemy.Attacks is not null)
        {
            yield return ("attacks", "A boss does the 'moves' of its 'stages', so 'attacks' does nothing. Remove it.");
        }

        if (enemy.SecondsBetweenAttacks is not null)
        {
            yield return ("secondsBetweenAttacks", "A boss waits as long as 'secondsBetweenMoves' of its stage says, so this does nothing. Remove it.");
        }

        if (enemy.MostAttackersAtOnce is not null)
        {
            yield return ("mostAttackersAtOnce", "A boss waits for nobody else, so this does nothing. Remove it.");
        }

        for (int index = 0; index < stages.Count; index++)
        {
            foreach ((string Path, string Message) mistake in FindMistakesOfStage(enemy, stages[index], moves, $"stages[{index}]"))
            {
                yield return mistake;
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfStage(
        EnemySettings enemy, BossStage stage, MovesFile? moves, string path)
    {
        if (stage.Moves.Count == 0)
        {
            yield return ($"{path}.moves", "This stage has no move, so the boss would only stand there. Add at least one.");
            yield break;
        }

        IEnumerable<string> all = [.. stage.Moves, .. stage.BeginsWith is string first ? [first] : Array.Empty<string>(), .. enemy.GameBegins ?? []];

        if (moves is not null && enemy.OnlyHitWhenOpen == true && !all.Any(move => MoveMeasure.IsEverOpen(moves, move)))
        {
            yield return (
                path,
                "Because of 'onlyHitWhenOpen', nobody could ever hit the boss in this stage. Add 'isOpen' to a 'rest' of one of its moves. When "
                    + "the code of the game opens it, name the move in 'gameBegins'.");
        }
    }

    /// <summary>Finds moves of bosses, and moves that the game begins, that are not there or hurt without a warning.</summary>
    public static IEnumerable<(string Path, string Message)> FindMistakesOfMoves(EnemiesFile file)
    {
        foreach ((string name, EnemySettings enemy) in file.Enemies)
        {
            // What is wrong with attacks is found with the attacks, because they can come without a warning.
            foreach ((string path, string move) in enemy.ListMoves().Where(move => !move.Path.StartsWith("attacks", StringComparison.Ordinal)))
            {
                string? mistake = EnemiesCheck.DescribeUnknownMove(file.Moves, move);

                if (mistake is null && !MoveMeasure.WarnsBeforeItHurts(file.Moves!.GetMove(move)))
                {
                    mistake = $"The move '{move}' hurts without a 'warn' before it, so nobody can avoid it. Begin the move with a 'warn'.";
                }

                if (mistake is not null)
                {
                    yield return ($"enemies.{name}.{path}", mistake);
                }
            }
        }
    }
}
