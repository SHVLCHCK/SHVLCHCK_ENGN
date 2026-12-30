// 261230_code
// 261230_documentation
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Finds out for which view a file is, and which of its entries only work in the other one.</summary>
internal static class SideViewCheck
{
    /// <summary>Says whether a file is for a view from the side, or gives null when it works from both.</summary>
    /// <remarks>The way in which enemies go decides, because every other entry only adds to it.</remarks>
    public static bool? IsForTheSide(EnemiesFile file)
    {
        EnemySettings? first = file.Enemies.Values.FirstOrDefault(enemy => IsForTheSide(enemy.Goes) is not null);

        if (first is not null)
        {
            return IsForTheSide(first.Goes);
        }

        return file.Enemies.Values.Any(enemy => enemy.CanBeJumpedOn == true || FindAttackWithJump(enemy, file.Moves) is not null) ? true : null;
    }

    public static IEnumerable<(string Path, string Message)> FindMistakes(EnemiesFile file)
    {
        const string EnemiesPath = "enemies";
        bool? isForTheSide = IsForTheSide(file);

        if (isForTheSide != true && file.MakesRoom is null && file.Enemies.Values.Any(enemy => enemy.Goes is EnemyWalk))
        {
            yield return (EnemiesPath, "Those who go with 'walk' make room for each other. Add 'makesRoom' to the file, beside 'enemies'.");
        }

        if (isForTheSide == true && file.MakesRoom is { TilesApart: > 0f } or { TilesPerSecond: > 0f })
        {
            yield return ("makesRoom", "Seen from the side, nobody makes room for others, so 'makesRoom' does nothing. Remove it.");
        }

        string? firstName = file.Enemies.FirstOrDefault(enemy => IsForTheSide(enemy.Value.Goes) is not null).Key;

        foreach ((string name, EnemySettings enemy) in file.Enemies)
        {
            string path = $"{EnemiesPath}.{name}";

            if (IsForTheSide(enemy.Goes) is bool own && own != isForTheSide)
            {
                yield return (
                    $"{path}.goes",
                    $"'{name}' goes with '{GetKind(enemy.Goes)}', which is for a game seen {Describe(own)}, but '{firstName}' goes with "
                        + $"'{GetKind(file.Enemies[firstName!].Goes)}', which is for one seen {Describe(!own)}. Use one file for each view.");
            }
            else
            {
                foreach ((string Path, string Message) mistake in FindMistakes(enemy, file.Moves, isForTheSide, path))
                {
                    yield return mistake;
                }
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(EnemySettings enemy, MovesFile? moves, bool? isForTheSide, string path)
    {
        if (isForTheSide == true && enemy.Before is not null)
        {
            yield return (
                $"{path}.before", "Seen from the side, an enemy goes as 'goes' says until it notices somebody, so 'before' does nothing. Remove it.");
        }

        if (isForTheSide == true && enemy.WaitsAtTiles is not null)
        {
            yield return (
                $"{path}.waitsAtTiles",
                "Seen from the side, nobody follows the hero or waits at a distance, so 'waitsAtTiles' does nothing. Remove it.");
        }

        if (isForTheSide == false && enemy.CanBeJumpedOn == true)
        {
            yield return (
                $"{path}.canBeJumpedOn",
                "Nobody can jump on an enemy that is seen from above, and 'walk' is only for that view. Remove 'canBeJumpedOn'.");
        }

        if (isForTheSide == false && FindAttackWithJump(enemy, moves) is int attack)
        {
            yield return (
                $"{path}.attacks[{attack}].move",
                $"The move '{enemy.Attacks![attack].Move}' has the part 'jump', which only works when seen from the side, and 'walk' is only for "
                    + "a view from above. Use 'dash' in the move.");
        }

        if (enemy.Goes is EnemyStand && enemy.Before is StrollBefore)
        {
            yield return ($"{path}.before", "It goes with 'stand', so it cannot stroll. Remove 'before', or let it go with 'walk'.");
        }
    }

    private static int? FindAttackWithJump(EnemySettings enemy, MovesFile? moves)
    {
        for (int index = 0; index < (enemy.Attacks?.Count ?? 0); index++)
        {
            if (moves?.Moves.GetValueOrDefault(enemy.Attacks![index].Move)?.Any(part => part is JumpPart) == true)
            {
                return index;
            }
        }

        return null;
    }

    private static bool? IsForTheSide(EnemyMovement movement)
    {
        return movement switch
        {
            EnemyWalk => false,
            EnemyPatrol or EnemyHop or EnemyFly => true,
            _ => null,
        };
    }

    private static string GetKind(EnemyMovement movement)
    {
        return movement switch
        {
            EnemyWalk => "walk",
            EnemyPatrol => "patrol",
            EnemyHop => "hop",
            EnemyFly => "fly",
            _ => "stand",
        };
    }

    private static string Describe(bool isFromTheSide)
    {
        return isFromTheSide ? "from the side" : "from above";
    }
}
