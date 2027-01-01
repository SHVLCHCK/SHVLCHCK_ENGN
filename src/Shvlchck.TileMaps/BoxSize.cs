// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.TileMaps;

/// <summary>The size of the box that somebody has on a map, for data files. The picture can be larger.</summary>
public sealed record BoxSize
{
    /// <summary>Gets how wide it is, in tiles.</summary>
    [DataValue("How wide it is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float TilesWide { get; init; }

    /// <summary>Gets how far it goes from its lower to its upper side on the picture, in tiles.</summary>
    [DataValue("How far it goes from the lower to the upper side on the picture, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float TilesHigh { get; init; }
}
