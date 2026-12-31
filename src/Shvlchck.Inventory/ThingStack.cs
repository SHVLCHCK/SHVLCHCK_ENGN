// 261231_code
// 261231_documentation
namespace Shvlchck.Inventory;

/// <summary>What lies in one square: a thing, and how many of it. A square without anything in it has the default of this.</summary>
/// <param name="Thing">The name of the thing.</param>
/// <param name="Count">How many there are.</param>
/// <param name="Variant">
/// What makes this one different from others with the same name, such as <c>plus-3</c> for a sword that was found with +3. The rules do not know what it
/// means, but they never put two different ones together. Null is the usual one.
/// </param>
public readonly record struct ThingStack(string Thing, int Count = 1, string? Variant = null)
{
    /// <summary>Gets whether nothing is there.</summary>
    public bool IsEmpty => Count <= 0;

    /// <summary>Finds out whether both can lie in the same square.</summary>
    /// <param name="other">The other one.</param>
    /// <returns>Whether they are the same thing and the same variant.</returns>
    public bool IsLike(in ThingStack other)
    {
        return Thing == other.Thing && Variant == other.Variant;
    }
}

/// <summary>One square of one grid.</summary>
/// <param name="Grid">The number of the grid, counted from 0.</param>
/// <param name="Square">The number of the square in it, counted from 0.</param>
public readonly record struct SquarePlace(int Grid, int Square);

/// <summary>What lies where, for a saved game.</summary>
/// <param name="Grid">The name of the grid.</param>
/// <param name="Square">The number of the square in it, counted from 0.</param>
/// <param name="Stack">What lies there.</param>
public sealed record PlacedThing(string Grid, int Square, ThingStack Stack);
