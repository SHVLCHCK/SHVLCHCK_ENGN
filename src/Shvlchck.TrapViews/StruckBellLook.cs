// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.TrapViews;

/// <summary>How a bell looks that dazes somebody. Use it as the type of a property in a data file.</summary>
public sealed record StruckBellLook
{
    /// <summary>Gets the picture of the bell with its rope.</summary>
    [DataValue("The picture of the bell with its rope.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets how high the picture is, in tiles.</summary>
    [DataValue("How high the picture is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    /// <summary>Gets how high above the ground it ends, in tiles.</summary>
    [DataValue("How high above the ground it ends, in tiles.", Minimum = 0, Maximum = 10)]
    public required float TilesUp { get; init; }

    /// <summary>Gets how far it swings to each side, in degrees.</summary>
    [DataValue("How far it swings to each side when it is struck, in degrees.", Minimum = 0, Maximum = 80)]
    public required float SwingDegrees { get; init; }

    /// <summary>Gets the color of the ring on the ground.</summary>
    [DataValue("The color of the ring that shows how near somebody has to be.")]
    public required Color Ring { get; init; }

    /// <summary>Gets the color of the ring while a blow would daze somebody.</summary>
    [DataValue("The color of the ring while a blow on the bell would daze somebody.")]
    public required Color RingReady { get; init; }

    /// <summary>Gets how wide the line of the ring is, in tiles.</summary>
    [DataValue("How wide the line of the ring is, in tiles.", Minimum = 0.005, Maximum = 1)]
    public required float RingWidth { get; init; }
}
