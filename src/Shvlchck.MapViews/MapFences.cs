// 270101_code
// 270101_documentation
using System.Collections.Immutable;

namespace Shvlchck.MapViews;

/// <summary>The sides on which a piece of a fence goes on.</summary>
[Flags]
internal enum FenceSides
{
    None = 0,
    Up = 1,
    Right = 2,
    Down = 4,
    Left = 8,
}

/// <summary>Finds the picture that fits the neighbors of a tile: the piece of a fence, or a gate from the front or from the side.</summary>
internal sealed class MapFences
{
    private const int SetsOfSides = 16;

    private readonly IReadOnlyDictionary<string, MapThing> things;
    private readonly string?[,] marks;
    private readonly Func<int, int, bool> isWall;
    private readonly Dictionary<string, Fence> fences = [];

    /// <param name="things">The things, by their marks.</param>
    /// <param name="fences">The fences, by their marks.</param>
    /// <param name="fileName">The file, for messages.</param>
    /// <param name="marks">The marks of the map, by column and row.</param>
    /// <param name="isWall">Says whether a wall is at a column and row, which can be outside of the map.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when the file names a thing or a side that does not exist.</exception>
    public MapFences(
        IReadOnlyDictionary<string, MapThing> things,
        IReadOnlyDictionary<string, MapFence> fences,
        string fileName,
        string?[,] marks,
        Func<int, int, bool> isWall)
    {
        this.things = things;
        this.marks = marks;
        this.isWall = isWall;

        foreach ((string name, MapThing thing) in things)
        {
            if (thing.FromSide is string side && !things.ContainsKey(side))
            {
                throw MapViewErrorCodes.CreateError(fileName, $"'things.{name}.fromSide' is '{side}', but 'things' has no '{side}'. Add it, or name another thing.");
            }
        }

        foreach ((string mark, MapFence fence) in fences)
        {
            this.fences.Add(mark, CreateFence(mark, fence, fileName));
        }
    }

    /// <summary>Finds what to draw for a thing at a tile. The thing must be in the file.</summary>
    public MapThing FindThing(string name, int column, int row)
    {
        if (fences.TryGetValue(name, out Fence? fence))
        {
            return fence.Pieces[(int)FindSides(fence, column, row)];
        }

        MapThing thing = things[name];
        return thing.FromSide is string side && IsInUprightFence(column, row) ? things[side] : thing;
    }

    /// <summary>Gets the names of all sets of sides, in the order of their numbers.</summary>
    internal static ImmutableArray<string> AllNames { get; } = [.. Enumerable.Range(0, SetsOfSides).Select(sides => GetName((FenceSides)sides))];

    /// <summary>Names a set of sides as the file does, such as <c>up-right</c>.</summary>
    internal static string GetName(FenceSides sides)
    {
        FenceSides[] order = [FenceSides.Up, FenceSides.Right, FenceSides.Down, FenceSides.Left];
        return sides == FenceSides.None
            ? "alone"
            : string.Join('-', order.Where(side => sides.HasFlag(side)).Select(side => side.ToString().ToLowerInvariant()));
    }

    private Fence CreateFence(string mark, MapFence fence, string fileName)
    {
        if (!things.TryGetValue(mark, out MapThing? usual))
        {
            throw MapViewErrorCodes.CreateError(fileName, $"'fences' has '{mark}', but 'things' has no '{mark}'. Add it. It is drawn where no other piece fits.");
        }

        MapThing[] pieces = [.. Enumerable.Repeat(usual, SetsOfSides)];

        foreach ((string sides, string thing) in fence.Pieces)
        {
            int index = AllNames.IndexOf(sides);

            if (index < 0)
            {
                throw MapViewErrorCodes.CreateError(
                    fileName, $"'fences.{mark}.pieces' has '{sides}', which is no set of sides. Use one of these: {string.Join(", ", AllNames)}.");
            }

            pieces[index] = things.TryGetValue(thing, out MapThing? piece)
                ? piece
                : throw MapViewErrorCodes.CreateError(
                    fileName, $"'fences.{mark}.pieces.{sides}' is '{thing}', but 'things' has no '{thing}'. Add it, or name another thing.");
        }

        return new Fence([mark, .. fence.Joins], pieces);
    }

    private FenceSides FindSides(Fence fence, int column, int row)
    {
        FenceSides sides = (Joins(fence, column, row + 1) ? FenceSides.Up : 0)
            | (Joins(fence, column + 1, row) ? FenceSides.Right : 0)
            | (Joins(fence, column, row - 1) ? FenceSides.Down : 0)
            | (Joins(fence, column - 1, row) ? FenceSides.Left : 0);

        // A row that comes to a wall or to the edge of the map goes on up to it.
        return sides switch
        {
            FenceSides.Up when isWall(column, row - 1) => FenceSides.Up | FenceSides.Down,
            FenceSides.Down when isWall(column, row + 1) => FenceSides.Up | FenceSides.Down,
            FenceSides.Left when isWall(column + 1, row) => FenceSides.Left | FenceSides.Right,
            FenceSides.Right when isWall(column - 1, row) => FenceSides.Left | FenceSides.Right,
            _ => sides,
        };
    }

    private bool Joins(Fence fence, int column, int row)
    {
        return GetMark(column, row) is string mark && fence.Joins.Contains(mark);
    }

    private bool IsInUprightFence(int column, int row)
    {
        return (IsFence(column, row + 1) || IsFence(column, row - 1)) && !IsFence(column - 1, row) && !IsFence(column + 1, row);
    }

    private bool IsFence(int column, int row)
    {
        return GetMark(column, row) is string mark && fences.ContainsKey(mark);
    }

    private string? GetMark(int column, int row)
    {
        return column >= 0 && row >= 0 && column < marks.GetLength(0) && row < marks.GetLength(1) ? marks[column, row] : null;
    }

    /// <param name="Joins">The marks that it joins, with its own.</param>
    /// <param name="Pieces">The thing for each set of <see cref="FenceSides"/>.</param>
    private sealed record Fence(HashSet<string> Joins, MapThing[] Pieces);
}
