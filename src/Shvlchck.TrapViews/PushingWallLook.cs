// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.TrapViews;

/// <summary>How walls look that push everybody along. Use it as the type of a property in a data file.</summary>
public sealed record PushingWallLook
{
    /// <summary>Gets how high the walls are, in tiles.</summary>
    [DataValue("How high they are, in tiles. They have to be lower than the walls of the room, which hide them.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    /// <summary>Gets the picture of their sides.</summary>
    [DataValue("The picture of their sides.", FileExtension = ".png")]
    public required string Sides { get; init; }

    /// <summary>Gets the picture of their upper side.</summary>
    [DataValue("The picture of their upper side.", FileExtension = ".png")]
    public required string Top { get; init; }

    /// <summary>Gets the color of the arrows on the ground.</summary>
    [DataValue("The color of the arrows on the ground where a wall comes. An attack has another color, because a wall hurts nobody.")]
    public required Color Arrows { get; init; }

    /// <summary>Gets how far apart the arrows are, in tiles.</summary>
    [DataValue("How far apart the arrows are, in tiles.", Minimum = 0.2, Maximum = 10)]
    public required float ArrowsApart { get; init; }

    /// <summary>Gets how large an arrow is, in tiles.</summary>
    [DataValue("How large an arrow is, in tiles.", Minimum = 0.05, Maximum = 5)]
    public required float ArrowSize { get; init; }
}
