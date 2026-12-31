// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.SavedGames;

/// <summary>What lies in one square of a bag or a chest. <see cref="GameMemory.SetThings"/> remembers it.</summary>
public sealed record SavedThing
{
    /// <summary>Gets the number of the square, counted from 0.</summary>
    [DataValue("The number of the square, counted from 0.", Minimum = 0, Maximum = 100000)]
    public required int Square { get; init; }

    /// <summary>Gets the name of the thing in the files of the game.</summary>
    [DataValue("The name of the thing in the files of the game.")]
    public required string Thing { get; init; }

    /// <summary>Gets how many of it lie there.</summary>
    [DataValue("How many of it lie there.", Minimum = 1, Maximum = 1000000000)]
    public required int Count { get; init; }

    /// <summary>
    /// Gets what makes this one different from others with the same name, such as <c>plus-3</c> for a sword that was found with +3, or null for a
    /// usual one. Only the game knows what it means.
    /// </summary>
    [DataValue("What makes this one different from others with the same name, such as 'plus-3'. Left out for a usual one.")]
    public string? Variant { get; init; }
}
