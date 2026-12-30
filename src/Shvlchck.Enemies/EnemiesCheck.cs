// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Finds mistakes in enemies that no schema can find, also those that only show together with the moves.</summary>
internal static class EnemiesCheck
{
    private const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    private const string EnemiesPath = "enemies";

    /// <returns>All mistakes with their places in the file. It is empty when everything is right.</returns>
    public static IReadOnlyList<string> FindMistakes(EnemiesFile file, byte[] contents)
    {
        string[] wrongNames =
        [
            .. file.Enemies.Keys.Where(name => !Regex.IsMatch(name, NamePattern)).Select(name =>
                $"{JsonPlaceFinder.FindName(contents, EnemiesPath, name)}: An enemy cannot have the name '{name}'. It must be lowercase "
                    + "letters and digits, with hyphens between words, such as large-rat."),
        ];

        // A wrong name cannot be a part of a path, so the place of any other mistake could not be found.
        return wrongNames.Length > 0
            ? wrongNames
            :
            [
                .. file.Enemies.SelectMany(enemy => FindMistakes(enemy.Value, file.Moves, $"{EnemiesPath}.{enemy.Key}"))
                    .Concat(SideViewCheck.FindMistakes(file))
                    .Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}"),
            ];
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(EnemySettings enemy, MovesFile? moves, string path)
    {
        return FindMistakesOfMind(enemy, path)
            .Concat((enemy.Attacks ?? []).SelectMany((attack, index) => FindMistakes(attack, enemy, moves, $"{path}.attacks[{index}]")))
            .Concat(FindOnesNobodyCanHit(enemy, moves, path));
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfMind(EnemySettings enemy, string path)
    {
        if (enemy.Before is not null && enemy.Notices is null)
        {
            yield return (
                $"{path}.before", "Without 'notices' it would never leave its home. Add 'notices', or remove 'before' so that it always follows.");
        }

        if (enemy.Notices is { GivesUpBeyondTiles: float beyond } notices && beyond < notices.WithinTiles)
        {
            yield return (
                $"{path}.notices.givesUpBeyondTiles",
                $"It notices somebody within {notices.WithinTiles} tiles, but would give up beyond {beyond}, so it would do both again and again. "
                    + "Make 'givesUpBeyondTiles' larger than 'withinTiles'.");
        }

        if (enemy.SecondsBetweenAttacks is { } pause && pause.Most < pause.Least)
        {
            yield return ($"{path}.secondsBetweenAttacks.most", DescribeWrongRange(pause));
        }

        if (enemy.Before is StrollBefore stroll && stroll.SecondsOfRest.Most < stroll.SecondsOfRest.Least)
        {
            yield return ($"{path}.before.secondsOfRest.most", DescribeWrongRange(stroll.SecondsOfRest));
        }
    }

    private static string DescribeWrongRange(SecondsBetween range)
    {
        return $"'most' is {range.Most}, but 'least' is {range.Least}. 'most' must not be less.";
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(
        EnemyAttack attack, EnemySettings enemy, MovesFile? moves, string path)
    {
        if (moves is null)
        {
            yield return (
                $"{path}.move",
                "An attack needs the file with the moves. Read it first with MovesFile.Load, and give it to EnemiesFile.Load as the third value.");
            yield break;
        }

        if (!moves.Moves.TryGetValue(attack.Move, out IReadOnlyList<MovePart>? parts))
        {
            yield return (
                $"{path}.move",
                $"There is no move '{attack.Move}'. The moves are {string.Join(", ", moves.Moves.Keys.Select(name => $"'{name}'"))}.");
            yield break;
        }

        if (attack.ComesWithoutWarning != true && !MoveMeasure.WarnsBeforeItHurts(parts))
        {
            yield return (
                $"{path}.move",
                $"The move '{attack.Move}' hurts without a 'warn' before it, so nobody can avoid it. Begin the move with a 'warn'. If this is "
                    + "meant, add 'comesWithoutWarning'.");
        }

        if (MoveMeasure.FindReach(moves, parts, enemy.Box) is float reach && attack.WithinTiles > reach)
        {
            yield return (
                $"{path}.withinTiles",
                $"The move '{attack.Move}' reaches only {MathF.Round(reach, 2)} tiles, so it would miss from {attack.WithinTiles}. Make "
                    + "'withinTiles' smaller, or let the move reach farther.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindOnesNobodyCanHit(EnemySettings enemy, MovesFile? moves, string path)
    {
        bool isEverOpen = moves is not null && (enemy.Attacks ?? []).Any(attack => MoveMeasure.IsEverOpen(moves, attack.Move));

        if (enemy.OnlyHitWhenOpen == true && !isEverOpen)
        {
            yield return (
                $"{path}.onlyHitWhenOpen",
                "No attack of this enemy has a 'rest' with 'isOpen', so nobody could ever hit it. Add 'isOpen' to a 'rest' of one of its moves, "
                    + "or remove 'onlyHitWhenOpen'.");
        }
    }
}
