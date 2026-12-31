// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.TrapViews;

/// <summary>How walls look that break. Use it as the type of a property in a data file.</summary>
public sealed record SoftWallLook
{
    /// <summary>Gets the picture of the walls.</summary>
    [DataValue("Their picture.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets how high they are, in tiles.</summary>
    [DataValue("How high they are, in tiles.", Minimum = 0.05, Maximum = 20)]
    public required float Height { get; init; }

    /// <summary>Gets the color of the inside of their pieces.</summary>
    [DataValue("The color of the inside of their pieces.")]
    public required Color Inside { get; init; }

    /// <summary>Gets into how many pieces each tile breaks.</summary>
    [DataValue("Into how many pieces each tile breaks.", Minimum = 2, Maximum = 40)]
    public required int Pieces { get; init; }
}
