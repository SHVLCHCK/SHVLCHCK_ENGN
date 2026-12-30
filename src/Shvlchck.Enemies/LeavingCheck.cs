// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Finds mistakes in what enemies leave, what they become, and whom they call.</summary>
internal static class LeavingCheck
{
    public static IEnumerable<(string Path, string Message)> FindMistakes(EnemiesFile file)
    {
        foreach (string name in file.Things?.Keys ?? [])
        {
            if (!Regex.IsMatch(name, EnemiesCheck.NamePattern))
            {
                yield return ("things", $"A thing cannot have the name '{name}'. It must be {EnemiesCheck.NamePatternMeaning}, such as large-heart.");
            }
        }

        foreach ((string name, EnemySettings enemy) in file.Enemies)
        {
            string path = $"enemies.{name}";

            if (enemy.Leaves is EnemyLeaves leaves && file.Things?.ContainsKey(leaves.Thing) != true)
            {
                yield return (
                    $"{path}.leaves.thing",
                    $"There is no thing '{leaves.Thing}'. The things are {EnemiesFile.ListNames(file.Things?.Keys ?? [])}. Describe it under 'things' "
                        + "of this file.");
            }

            if (enemy.SplitsInto is EnemySplit split && FindMistake(file, name, enemy, split) is string mistake)
            {
                yield return ($"{path}.splitsInto.enemy", mistake);
            }

            foreach ((string movePath, string move) in enemy.ListMoves())
            {
                if (FindUnknownCalled(file, move) is string called)
                {
                    yield return (
                        $"{path}.{movePath}",
                        $"The move '{move}' calls '{called}', but there is no such enemy in this file. The enemies are "
                            + $"{EnemiesFile.ListNames(file.Enemies.Keys)}.");
                }
            }
        }
    }

    private static string? FindMistake(EnemiesFile file, string name, EnemySettings enemy, EnemySplit split)
    {
        if (!file.Enemies.TryGetValue(split.Enemy, out EnemySettings? next))
        {
            return $"There is no enemy '{split.Enemy}'. The enemies are {EnemiesFile.ListNames(file.Enemies.Keys)}.";
        }

        if (next.Box.TilesWide > enemy.Box.TilesWide || next.Box.TilesHigh > enemy.Box.TilesHigh)
        {
            return $"The box of '{split.Enemy}' is larger than the one of '{name}', so it could appear in a wall. Make it smaller.";
        }

        HashSet<string> seen = [name];

        for (string? other = split.Enemy; other is not null; other = file.Enemies.GetValueOrDefault(other)?.SplitsInto?.Enemy)
        {
            if (!seen.Add(other))
            {
                return $"'{other}' comes out of itself again, so the fight would never end. Let the last one split into nobody.";
            }
        }

        return null;
    }

    private static string? FindUnknownCalled(EnemiesFile file, string move)
    {
        return file.Moves?.Moves.GetValueOrDefault(move)?.OfType<CallPart>().FirstOrDefault(call => !file.Enemies.ContainsKey(call.Enemy))?.Enemy;
    }
}
