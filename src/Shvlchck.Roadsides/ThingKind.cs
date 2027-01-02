// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Roadsides;

/// <summary>The size of a kind of thing beside the road, for data files. How it looks is up to the game.</summary>
public sealed record ThingKind
{
    /// <summary>Gets how wide it is, from one side to the other.</summary>
    [DataValue("How wide it is. Things that are narrower than a meter may stand in others, such as grass under a tree.", Minimum = 0.01, Maximum = 200)]
    public required float Width { get; init; }

    /// <summary>Gets how high it is.</summary>
    [DataValue("How high it is. Things that are higher than about a meter only stand where they do not hide the road from a driver.", Minimum = 0.01, Maximum = 500)]
    public required float Height { get; init; }

    /// <summary>Gets how deep it is, or null when it is as deep as it is wide.</summary>
    [DataValue("How deep it is, from its front to its back, such as for a flat sign. Left out, it is as deep as it is wide.", Minimum = 0.01, Maximum = 200)]
    public float? Depth { get; init; }

    /// <summary>Gets how different the sizes are, or null when all have the same size.</summary>
    [DataValue("How much larger or smaller each one may be, as a share of its size. Left out, all have the same size.", Minimum = 0, Maximum = 0.9)]
    public float? SizeVariation { get; init; }

    /// <summary>Gets the part that stops a car, or null for a thing through which a car can drive.</summary>
    [DataValue("The part that stops a car. Left out, a car drives through it.")]
    public SolidPart? Solid { get; init; }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Width, 0.01f, 200f, nameof(Width));
        NumberCheck.ThrowIfOutside(Height, 0.01f, 500f, nameof(Height));
        NumberCheck.ThrowIfOutside(Depth ?? Width, 0.01f, 200f, nameof(Depth));
        NumberCheck.ThrowIfOutside(SizeVariation ?? 0f, 0f, 0.9f, nameof(SizeVariation));
        Solid?.ThrowIfWrong();
    }
}
