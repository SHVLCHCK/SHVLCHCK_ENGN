// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Finds mistakes in enemies that no schema can find, also those that only show together with the moves.</summary>
internal static class EnemiesCheck
{
    internal const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    internal const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words";
    private const string EnemiesPath = "enemies";

    /// <returns>All mistakes with their places in the file. It is empty when everything is right.</returns>
    public static IReadOnlyList<string> FindMistakes(EnemiesFile file, byte[] contents)
    {
        string[] wrongNames =
        [
            .. file.Enemies.Keys.Where(name => !Regex.IsMatch(name, NamePattern)).Select(name =>
                $"{JsonPlaceFinder.FindName(contents, EnemiesPath, name)}: An enemy cannot have the name '{name}'. It must be "
                    + $"{NamePatternMeaning}, such as large-rat."),
        ];

        // A wrong name cannot be a part of a path, so the place of any other mistake could not be found.
        return wrongNames.Length > 0
            ? wrongNames
            :
            [
                .. file.Enemies.SelectMany(enemy => FindMistakes(enemy.Value, file.Moves, $"{EnemiesPath}.{enemy.Key}"))
                    .Concat(BossCheck.FindMistakes(file))
                    .Concat(BossCheck.FindMistakesOfMoves(file))
                    .Concat(LeavingCheck.FindMistakes(file))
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

    private static string DescribeWrongRange(SecondsRange range)
    {
        return $"'most' is {range.Most}, but 'least' is {range.Least}. 'most' must not be less.";
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(
        EnemyAttack attack, EnemySettings enemy, MovesFile? moves, string path)
    {
        if (DescribeUnknownMove(moves, attack.Move) is string mistake)
        {
            yield return ($"{path}.move", mistake);
            yield break;
        }

        IReadOnlyList<MovePart> parts = moves!.GetMove(attack.Move);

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
        bool isEverOpen = moves is not null && enemy.ListMoves().Any(move => MoveMeasure.IsEverOpen(moves, move.Move));

        // For a boss, each stage is looked at, see BossCheck.
        if (enemy.OnlyHitWhenOpen == true && enemy.Stages is null && !isEverOpen)
        {
            yield return (
                $"{path}.onlyHitWhenOpen",
                "No attack of this enemy has a 'rest' with 'isOpen', so nobody could ever hit it. Add 'isOpen' to a 'rest' of one of its moves, "
                    + "or remove 'onlyHitWhenOpen'. When the code of the game opens it, name the move in 'gameBegins'. Something that only hurts and is "
                    + "never beaten, such as spikes, does not need it: give it 'health' 1000000 instead.");
        }
    }

    /// <summary>Says what is wrong with the name of a move that an enemy does, or gives null.</summary>
    internal static string? DescribeUnknownMove(MovesFile? moves, string move)
    {
        if (moves is null)
        {
            return "A move needs the file with the moves. Read it first with MovesFile.Load, and give it to EnemiesFile.Load as the third value.";
        }

        return moves.Moves.ContainsKey(move) ? null : $"There is no move '{move}'. The moves are {EnemiesFile.ListNames(moves.Moves.Keys)}.";
    }
}
