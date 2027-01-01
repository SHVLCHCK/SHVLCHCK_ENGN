// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Roadsides;

/// <summary>Things at random places beside the road, for data files.</summary>
public sealed record ThingGroup
{
    /// <summary>Gets the names of the kinds. Each thing is one of them by chance.</summary>
    [DataValue("The names of the kinds. Each thing is one of them by chance. A name that is there twice comes twice as often.")]
    public required IReadOnlyList<string> Kinds { get; init; }

    /// <summary>Gets how many things to try.</summary>
    [DataValue("How many things to try. One that would hide the road or stand in something else is left out.", Minimum = 1, Maximum = 20000)]
    public required int Count { get; init; }

    /// <summary>Gets how near the road they begin.</summary>
    [DataValue("How far they are at least from the edge of the road.", Minimum = 0, Maximum = 1000)]
    public required float Nearest { get; init; }

    /// <summary>Gets how far from the road they end.</summary>
    [DataValue("How far they are at most from the edge of the road. Those that stand together may be a little farther.", Minimum = 0, Maximum = 1000)]
    public required float Farthest { get; init; }

    /// <summary>Gets how many of them stand together, or null when each one stands alone.</summary>
    [DataValue("How many of them stand together. Left out, each one stands alone.", Minimum = 1, Maximum = 200)]
    public int? Together { get; init; }

    /// <summary>Gets how far those that stand together are from their middle at most.</summary>
    [DataValue("How far those that stand together are from their middle at most.", Minimum = 0, Maximum = 300)]
    public float? Spread { get; init; }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Count, 1f, 20000f, nameof(Count));
        NumberCheck.ThrowIfOutside(Nearest, 0f, 1000f, nameof(Nearest));
        NumberCheck.ThrowIfOutside(Farthest, 0f, 1000f, nameof(Farthest));
        NumberCheck.ThrowIfOutside(Together ?? 1, 1f, 200f, nameof(Together));
        NumberCheck.ThrowIfOutside(Spread ?? 0f, 0f, 300f, nameof(Spread));
    }
}
