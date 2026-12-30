// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>Finds mistakes in moves that no schema can find.</summary>
internal static class MovesCheck
{
    /// <returns>All mistakes with their places in the file. It is empty when everything is right.</returns>
    public static IReadOnlyList<string> FindMistakes(MovesFile file, byte[] contents)
    {
        string[] wrongNames = [.. file.Moves.Keys.Where(name => !Regex.IsMatch(name, MovesFile.NamePattern))];

        if (wrongNames.Length > 0)
        {
            // Such a name cannot be a part of a path, so the place of any other mistake could not be found.
            return
            [
                .. wrongNames.Select(name =>
                    $"{JsonPlaceFinder.FindName(contents, MovesFile.MovesPath, name)}: A move cannot have the name '{name}'. It must be "
                        + $"{MovesFile.NamePatternMeaning}."),
            ];
        }

        return
        [
            .. file.Moves.SelectMany(move => FindMistakes(file, move.Key, move.Value))
                .Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}"),
        ];
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(MovesFile file, string name, IReadOnlyList<MovePart> parts)
    {
        string path = $"{MovesFile.MovesPath}.{name}";

        if (parts.Count == 0)
        {
            yield return (path, $"The move '{name}' has no part. Give it at least one, such as a 'strike'.");
        }

        for (int index = 0; index < parts.Count; index++)
        {
            string partPath = $"{path}[{index}]";

            foreach ((string Path, string Message) mistake in FindUnknownMoves(file, parts[index], partPath))
            {
                yield return mistake;
            }

            if (parts[index] is DashPart dash && FindValueWithoutDamage(dash) is string value)
            {
                yield return ($"{partPath}.{value}", $"A dash hurts nobody without 'damage', so '{value}' does nothing. Add 'damage', or remove it.");
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindUnknownMoves(MovesFile file, MovePart part, string partPath)
    {
        for (int index = 0; index < (part.StopsFor?.Count ?? 0); index++)
        {
            if (!file.Moves.ContainsKey(part.StopsFor![index]))
            {
                yield return ($"{partPath}.stopsFor[{index}]", DescribeUnknown(file, part.StopsFor[index]));
            }
        }

        if (part is RestPart { Next: string next } && !file.Moves.ContainsKey(next))
        {
            yield return ($"{partPath}.next", DescribeUnknown(file, next));
        }
    }

    private static string DescribeUnknown(MovesFile file, string name)
    {
        return $"There is no move '{name}'. The moves are {MovesFile.ListNames(file.Moves.Keys)}.";
    }

    private static string? FindValueWithoutDamage(DashPart dash)
    {
        return dash switch
        {
            { Damage: not null } => null,
            { TilesAround: not null } => "tilesAround",
            { Push: not null } => "push",
            { DazedSeconds: not null } => "dazedSeconds",
            { FreezeSeconds: not null } => "freezeSeconds",
            { HitsOwnSide: not null } => "hitsOwnSide",
            _ => null,
        };
    }
}
