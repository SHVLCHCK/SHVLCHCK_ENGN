// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Roadsides;

/// <summary>Things along the road, all equally far apart, for data files.</summary>
public sealed record ThingRow
{
    /// <summary>Gets the names of the kinds, which take turns.</summary>
    [DataValue("The names of the kinds. With more than one, they take turns.")]
    public required IReadOnlyList<string> Kinds { get; init; }

    /// <summary>Gets the side of the road.</summary>
    [DataValue("The side of the road, in the direction of driving.")]
    public required RowSide Side { get; init; }

    /// <summary>Gets the name of the point of the road where the row begins, or null for a row along the whole road.</summary>
    [DataValue("The name of the point of the road where the row begins. Use it together with \"to\". Left out, the row goes along the whole road.")]
    public string? From { get; init; }

    /// <summary>Gets the name of the point of the road where the row ends.</summary>
    [DataValue("The name of the point of the road where the row ends.")]
    public string? To { get; init; }

    /// <summary>Gets how far it is from one thing to the next.</summary>
    [DataValue("How far it is from one thing to the next.", Minimum = 1, Maximum = 1000)]
    public required float Gap { get; init; }

    /// <summary>Gets how far the middle of each thing is from the edge of the road.</summary>
    [DataValue("How far the middle of each thing is from the edge of the road.", Minimum = 0, Maximum = 300)]
    public required float Distance { get; init; }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Gap, 1f, 1000f, nameof(Gap));
        NumberCheck.ThrowIfOutside(Distance, 0f, 300f, nameof(Distance));
    }
}
