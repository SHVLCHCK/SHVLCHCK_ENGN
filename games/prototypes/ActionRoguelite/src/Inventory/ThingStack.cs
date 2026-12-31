// 261231_code
// 261231_documentation
namespace Shvlchck.Games.ActionRoguelite.Inventory;

/// <summary>What lies in one square: a thing, and how many of it. Without anything in it, a square has the default of this.</summary>
/// <param name="Thing">The name of the thing.</param>
/// <param name="Count">How many there are.</param>
/// <param name="Variant">
/// What makes this one different from others with the same name, such as <c>plus-3</c> for a sword that was found with +3. The rules do not know what it
/// means, but they never put two different ones together. Null is the usual one.
/// </param>
internal readonly record struct ThingStack(string Thing, int Count = 1, string? Variant = null)
{
    public bool IsEmpty => Count <= 0;

    /// <summary>Whether both can lie in the same square.</summary>
    public bool IsLike(in ThingStack other)
    {
        return Thing == other.Thing && Variant == other.Variant;
    }
}

/// <summary>What the rules need to know about a thing.</summary>
/// <param name="Kind">What it is, such as <c>hat</c>. Squares can accept only some kinds.</param>
/// <param name="MostInSquare">How many of it fit into one square.</param>
/// <param name="Order">Where it goes when a grid is sorted. The lowest comes first.</param>
internal sealed record ThingRule(string Kind, int MostInSquare, int Order);

/// <summary>What one square accepts.</summary>
/// <param name="Accepts">The kinds of things, or null for all of them.</param>
/// <param name="IsNeeded">Whether it must never become empty, such as the tool in her hands. Something else can take the place of what is in it.</param>
internal sealed record SquareRule(IReadOnlyList<string>? Accepts = null, bool IsNeeded = false);

/// <summary>A grid of squares, such as a bag, a chest or what somebody wears.</summary>
/// <param name="Name">Its name, which saved games use.</param>
/// <param name="Squares">What each of its squares accepts.</param>
internal sealed record GridRule(string Name, IReadOnlyList<SquareRule> Squares)
{
    /// <summary>Makes a grid that accepts everything.</summary>
    public static GridRule CreateOpen(string name, int squares)
    {
        return new GridRule(name, [.. Enumerable.Repeat(new SquareRule(), squares)]);
    }
}

/// <summary>One square of one grid.</summary>
/// <param name="Grid">The number of the grid, counted from 0.</param>
/// <param name="Square">The number of the square in it, counted from 0.</param>
internal readonly record struct SquarePlace(int Grid, int Square);

/// <summary>What lies where, for saving.</summary>
/// <param name="Grid">The name of the grid.</param>
/// <param name="Square">The number of the square in it, counted from 0.</param>
/// <param name="Stack">What lies there.</param>
internal sealed record PlacedThing(string Grid, int Square, ThingStack Stack);
