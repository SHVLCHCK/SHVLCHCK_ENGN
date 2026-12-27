// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.SavedGames;

/// <summary>A tile of an area in a saved game.</summary>
public readonly record struct SavedTile
{
    /// <summary>Gets its column, counted from 0 at the left.</summary>
    [DataValue("Its column, counted from 0 at the left.", Minimum = 0, Maximum = 100000)]
    public required int Column { get; init; }

    /// <summary>Gets its row, counted from 0 at the bottom.</summary>
    [DataValue("Its row, counted from 0 at the bottom.", Minimum = 0, Maximum = 100000)]
    public required int Row { get; init; }
}
