// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>Turns the drawing of a battle into its map and its people, and finds what a schema cannot.</summary>
internal static class BattleReader
{
    /// <summary>Reads a battle.</summary>
    /// <param name="fileName">The name of the file, for the mistakes.</param>
    /// <param name="file">What is in it.</param>
    /// <param name="pieces">What everybody can do.</param>
    /// <param name="grounds">The kinds of ground.</param>
    /// <exception cref="ShvlchckException">Thrown when the battle is impossible. The message lists all mistakes.</exception>
    public static BattleSetup Read(string fileName, BattleFile file, PiecesFile pieces, GroundFile grounds)
    {
        List<string> mistakes = [.. FindMistakesInLegend(file, pieces, grounds), .. FindMistakesInRows(file), .. FindMistakesInHoles(file, pieces)];

        if (mistakes.Count == 0)
        {
            Dictionary<string, GridPlace> holes = ReadHoles(file);
            BattleNumbers numbers = new(
                pieces.HeartsForPushAgainst, pieces.HeartsForDaze, pieces.TurnsDazed, pieces.TurnsHeld, grounds.HeapSteps);
            BattleSetup setup = new(ReadMap(file, grounds), GiveNames(ReadPieces(file, pieces, holes)), numbers)
            {
                Holes = [.. holes.Values],
                HasHiddenAreas = file.HidesAreas,
            };
            mistakes.AddRange(setup.FindMistakes());

            if (mistakes.Count == 0)
            {
                return setup;
            }
        }

        throw DataMistake.In(fileName, mistakes);
    }

    private static IEnumerable<string> FindMistakesInLegend(BattleFile file, PiecesFile pieces, GroundFile grounds)
    {
        foreach ((string character, BattleTileEntry tile) in file.Legend)
        {
            if (character.Length != 1)
            {
                yield return $"The name '{character}' in 'legend' must be exactly one character.";
            }

            if (!grounds.Grounds.ContainsKey(tile.Ground))
            {
                yield return $"'{character}' in 'legend': {DataMistake.DescribeUnknown("ground", tile.Ground, grounds.Grounds.Keys)}";
            }

            if (tile.Piece is not null && !pieces.Pieces.ContainsKey(tile.Piece))
            {
                yield return $"'{character}' in 'legend': {DataMistake.DescribeUnknown("piece", tile.Piece, pieces.Pieces.Keys)}";
            }

            if (tile.Piece is null != tile.Side is null)
            {
                yield return $"'{character}' in 'legend' needs both 'piece' and 'side', or neither of them.";
            }
        }
    }

    private static IEnumerable<string> FindMistakesInRows(BattleFile file)
    {
        if (file.Rows.Count == 0 || file.Rows[0].Length == 0)
        {
            yield return "'rows' needs at least one line with at least one character.";
            yield break;
        }

        foreach ((int index, string row) in file.Rows.Index())
        {
            if (row.Length != file.Rows[0].Length)
            {
                yield return $"Line {index + 1} of 'rows' has {row.Length} characters, but the first one has {file.Rows[0].Length}.";
            }

            foreach ((int column, char character) in row.Index())
            {
                if (!file.Legend.ContainsKey(character.ToString()))
                {
                    yield return $"Line {index + 1}, character {column + 1} of 'rows' is '{character}', which 'legend' does not explain.";
                }
            }
        }
    }

    private static IEnumerable<string> FindMistakesInHoles(BattleFile file, PiecesFile pieces)
    {
        string[] holes = [.. file.Legend.Values.Select(tile => tile.Hole).OfType<string>()];

        foreach (string hole in holes.CountBy(hole => hole).Where(count => count.Value > 1).Select(count => count.Key))
        {
            yield return $"Two characters in 'legend' have the hole '{hole}'. Give each hole a name of its own.";
        }

        foreach ((string character, BattleTileEntry tile) in file.Legend.Where(entry => entry.Value.Hole is not null))
        {
            int count = file.Rows.Sum(row => row.Count(other => other.ToString() == character));

            if (count != 1)
            {
                yield return $"The hole '{tile.Hole}' needs exactly one tile, but '{character}' is {count} times in 'rows'.";
            }
        }

        foreach ((int index, ArrivalEntry arrival) in (file.Arrivals ?? []).Index())
        {
            if (!holes.Contains(arrival.Hole))
            {
                yield return $"Number {index + 1} of 'arrivals': {DataMistake.DescribeUnknown("hole", arrival.Hole, holes)}";
            }

            if (!pieces.Pieces.ContainsKey(arrival.Piece))
            {
                yield return $"Number {index + 1} of 'arrivals': {DataMistake.DescribeUnknown("piece", arrival.Piece, pieces.Pieces.Keys)}";
            }
        }
    }

    private static BattleMap ReadMap(BattleFile file, GroundFile grounds)
    {
        Dictionary<string, GroundKind> kinds = grounds.Grounds.ToDictionary(ground => ground.Key, ground => ground.Value.ToKind(ground.Key));

        // The drawing begins with the highest row, and the map with the lowest one.
        IEnumerable<GroundKind> tiles =
            from row in file.Rows.Reverse()
            from character in row
            select kinds[file.Legend[character.ToString()].Ground];
        return new BattleMap(file.Rows[0].Length, [.. tiles]);
    }

    /// <summary>Finds the tile of each hole, in the order in which one reads the drawing.</summary>
    private static Dictionary<string, GridPlace> ReadHoles(BattleFile file)
    {
        Dictionary<string, GridPlace> holes = [];

        foreach ((GridPlace place, BattleTileEntry tile) in ReadTiles(file))
        {
            if (tile.Hole is string hole)
            {
                holes[hole] = place;
            }
        }

        return holes;
    }

    private static IEnumerable<(GridPlace Place, BattleTileEntry Tile)> ReadTiles(BattleFile file)
    {
        return from row in file.Rows.Index()
               from tile in row.Item.Index()
               select (new GridPlace(tile.Index, file.Rows.Count - 1 - row.Index), file.Legend[tile.Item.ToString()]);
    }

    /// <summary>
    /// Lists everybody in the order in which one reads the drawing, and then whoever comes later. The villagers are first.
    /// </summary>
    private static List<BattlePiece> ReadPieces(BattleFile file, PiecesFile pieces, Dictionary<string, GridPlace> holes)
    {
        Dictionary<string, PieceKind> kinds = pieces.Pieces.ToDictionary(piece => piece.Key, piece => piece.Value.ToKind(piece.Key));
        List<BattlePiece> found = [];

        foreach ((GridPlace place, BattleTileEntry tile) in ReadTiles(file))
        {
            if (tile is { Piece: string key, Side: Side side })
            {
                found.Add(new BattlePiece(kinds[key].Name, kinds[key], side, place));
            }
        }

        foreach (ArrivalEntry arrival in file.Arrivals ?? [])
        {
            PieceKind kind = kinds[arrival.Piece];
            found.Add(new BattlePiece(kind.Name, kind, arrival.Side, holes[arrival.Hole], arrival.Round));
        }

        return [.. found.OrderBy(piece => piece.Side)];
    }

    /// <summary>Gives a number to everybody who is not the only one with their name, such as "Rat 2".</summary>
    private static List<BattlePiece> GiveNames(List<BattlePiece> pieces)
    {
        Dictionary<string, int> counts = pieces.CountBy(piece => piece.Name).ToDictionary();
        Dictionary<string, int> given = [];
        List<BattlePiece> named = [];

        foreach (BattlePiece piece in pieces)
        {
            int number = given.GetValueOrDefault(piece.Name) + 1;
            given[piece.Name] = number;
            named.Add(counts[piece.Name] == 1 ? piece : piece with { Name = $"{piece.Name} {number}" });
        }

        return named;
    }
}
