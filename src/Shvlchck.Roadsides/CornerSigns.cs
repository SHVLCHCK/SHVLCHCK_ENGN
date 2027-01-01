// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Roadsides;

/// <summary>Signs on the outer side of sharp corners, for data files. They face the drivers who come toward them.</summary>
public sealed record CornerSigns
{
    /// <summary>Gets the name of the kind.</summary>
    [DataValue("The name of the kind of the signs.")]
    public required string Kind { get; init; }

    /// <summary>Gets the largest radius of a corner that gets signs.</summary>
    [DataValue("Corners with at most this radius get signs. A point of the road without a radius gets none.", Minimum = 1, Maximum = 5000)]
    public required float MostRadius { get; init; }

    /// <summary>Gets how many signs each of these corners has.</summary>
    [DataValue("How many signs stand in each of these corners.", Minimum = 1, Maximum = 20)]
    public required int Count { get; init; }

    /// <summary>Gets how far it is from one sign to the next.</summary>
    [DataValue("How far it is from one sign to the next, along the road.", Minimum = 1, Maximum = 100)]
    public required float Gap { get; init; }

    /// <summary>Gets how far the signs are from the edge of the road.</summary>
    [DataValue("How far the signs are from the edge of the road.", Minimum = 0, Maximum = 100)]
    public required float Distance { get; init; }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(MostRadius, 1f, 5000f, nameof(MostRadius));
        NumberCheck.ThrowIfOutside(Count, 1f, 20f, nameof(Count));
        NumberCheck.ThrowIfOutside(Gap, 1f, 100f, nameof(Gap));
        NumberCheck.ThrowIfOutside(Distance, 0f, 100f, nameof(Distance));
    }
}
