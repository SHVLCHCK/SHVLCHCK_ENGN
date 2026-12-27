// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.TopDown;

/// <summary>How somebody who walks straight against the end of a wall gets around it, for data files.</summary>
public sealed record CornerHelp
{
    /// <summary>Gets how far somebody goes aside for it by themselves, in tiles. 0 turns the help off.</summary>
    [DataValue("How far somebody goes aside for it by themselves, in tiles. 0 turns the help off.", Minimum = 0, Maximum = 2)]
    public required float TilesAside { get; init; }

    /// <summary>Gets how far the way may lean to the side and still count as straight.</summary>
    [DataValue(
        "How far a stick may lean to the side while the player still walks straight, as a part of the way ahead. 0 is not at all, and 1 "
            + "is a diagonal.",
        Minimum = 0,
        Maximum = 1)]
    public required float MostLean { get; init; }
}
