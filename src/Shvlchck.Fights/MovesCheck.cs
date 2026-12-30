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
        // A wrong name cannot be a part of a path, so the place of any other mistake could not be found.
        string[] wrongNames =
        [
            .. FindWrongNames(contents, MovesFile.MovesPath, "move", file.Moves.Keys),
            .. FindWrongNames(contents, MovesFile.ShotsPath, "shot", file.Shots?.Keys),
            .. FindWrongNames(contents, MovesFile.CloudsPath, "cloud", file.Clouds?.Keys),
        ];

        return wrongNames.Length > 0
            ? wrongNames
            :
            [
                .. file.Moves.SelectMany(move => FindMistakes(file, move.Key, move.Value))
                    .Concat(FindUnknownCloudsOfShots(file))
                    .Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}"),
            ];
    }

    private static IEnumerable<string> FindWrongNames(byte[] contents, string path, string kind, IEnumerable<string>? names)
    {
        return (names ?? []).Where(name => !Regex.IsMatch(name, MovesFile.NamePattern)).Select(name =>
            $"{JsonPlaceFinder.FindName(contents, path, name)}: A {kind} cannot have the name '{name}'. It must be "
                + $"{MovesFile.NamePatternMeaning}.");
    }

    private static IEnumerable<(string Path, string Message)> FindUnknownCloudsOfShots(MovesFile file)
    {
        return (file.Shots ?? new Dictionary<string, ShotSettings>())
            .Where(shot => shot.Value.Leaves is string cloud && file.Clouds?.ContainsKey(cloud) != true)
            .Select(shot => ($"{MovesFile.ShotsPath}.{shot.Key}.leaves", DescribeUnknownCloud(file, shot.Value.Leaves!)));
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

            foreach ((string Path, string Message) mistake in FindMistakesOfAttack(file, parts[index], partPath))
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

        if (part is DashPart { AtWall: string move } && !file.Moves.ContainsKey(move))
        {
            yield return ($"{partPath}.atWall", DescribeUnknown(file, move));
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfAttack(MovesFile file, MovePart part, string partPath)
    {
        if (part is WarnPart { StopsAimingBefore: float before } && before > part.Seconds)
        {
            yield return (
                $"{partPath}.stopsAimingBefore",
                $"The warning takes only {part.Seconds} seconds, so it would never aim. Make 'stopsAimingBefore' smaller, or 'seconds' larger.");
        }

        if (part is LeavePart { Cloud: string cloud } && file.Clouds?.ContainsKey(cloud) != true)
        {
            yield return ($"{partPath}.cloud", DescribeUnknownCloud(file, cloud));
        }

        if (part is not ShootPart shoot)
        {
            yield break;
        }

        if (file.Shots?.ContainsKey(shoot.Shot) != true)
        {
            yield return (
                $"{partPath}.shot",
                $"There is no shot '{shoot.Shot}'. The shots are {MovesFile.ListNames(file.Shots?.Keys ?? [])}. Describe it under 'shots' of "
                    + "this file.");
        }

        if ((shoot.Count ?? 1) > 1 && shoot.Degrees is null)
        {
            yield return (
                $"{partPath}.count", "Without 'degrees' all shots would fly on top of each other. Add it, such as 40 for a fan or 360 for a ring.");
        }

        if ((shoot.Count ?? 1) == 1 && shoot.Degrees is not null)
        {
            yield return ($"{partPath}.degrees", "One shot flies where the fighter aims, so 'degrees' does nothing. Add a 'count', or remove it.");
        }
    }

    private static string DescribeUnknownCloud(MovesFile file, string name)
    {
        return $"There is no cloud '{name}'. The clouds are {MovesFile.ListNames(file.Clouds?.Keys ?? [])}. Describe it under 'clouds' of this "
            + "file.";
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
