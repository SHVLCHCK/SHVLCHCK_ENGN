// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.TrapViews;

/// <summary>How dug holes look. Use it as the type of a property in a data file.</summary>
public sealed record DugHoleLook
{
    /// <summary>Gets the picture of the soil around a hole.</summary>
    [DataValue("The picture of the soil around it.", FileExtension = ".png")]
    public required string Rim { get; init; }

    /// <summary>Gets how wide that soil is, in tiles.</summary>
    [DataValue("How wide the soil around it is, in tiles.", Minimum = 0.01, Maximum = 1)]
    public required float RimWidth { get; init; }

    /// <summary>Gets how high that soil is, in tiles.</summary>
    [DataValue("How high that soil is, in tiles.", Minimum = 0, Maximum = 1)]
    public required float RimHeight { get; init; }

    /// <summary>Gets the color inside at the edge.</summary>
    [DataValue("The color inside at its edge. It gets darker to the middle.")]
    public required Color Inside { get; init; }

    /// <summary>Gets how many seconds a hole takes to open or to close.</summary>
    [DataValue("How many seconds it takes to open or to close.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsToOpen { get; init; }
}
