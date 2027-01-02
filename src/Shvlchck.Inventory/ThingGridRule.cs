// 270101_code
// 261231_documentation
namespace Shvlchck.Inventory;

/// <summary>What the rules need to know about a thing.</summary>
/// <param name="Kind">What it is, such as <c>hat</c>. Squares can accept only some kinds.</param>
/// <param name="MostInSquare">How many of it fit into one square.</param>
/// <param name="Order">Where it goes when a grid is sorted. The lowest comes first.</param>
public sealed record ThingRule(string Kind, int MostInSquare, int Order);

/// <summary>What one square accepts.</summary>
/// <param name="Accepts">The kinds of things, or null for all of them.</param>
/// <param name="IsNeeded">Whether it must never become empty, such as a tool in the hands. Something else can take the place of what is in it.</param>
/// <param name="Word">The word beside it on a page, such as <c>Head</c>, or null. The rules do not use it.</param>
public sealed record SquareRule(IReadOnlyList<string>? Accepts = null, bool IsNeeded = false, string? Word = null);

/// <summary>A grid of squares, such as a bag, a chest or what somebody wears.</summary>
/// <param name="Name">Its name, which saved games use.</param>
/// <param name="Squares">What each of its squares accepts.</param>
public sealed record ThingGridRule(string Name, IReadOnlyList<SquareRule> Squares)
{
    /// <summary>Makes a grid that accepts everything.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="squares">How many squares it has.</param>
    /// <returns>The grid.</returns>
    public static ThingGridRule CreateOpen(string name, int squares)
    {
        return new ThingGridRule(name, [.. Enumerable.Repeat(new SquareRule(), squares)]);
    }
}

/// <summary>Something that somebody wants to move from one grid to another, for <see cref="ThingGrids.Allows"/>.</summary>
/// <param name="Stack">What moves, and how many of it.</param>
/// <param name="From">The number of the grid in which it is.</param>
/// <param name="To">The number of the grid to which it goes.</param>
public readonly record struct ThingMove(ThingStack Stack, int From, int To);
