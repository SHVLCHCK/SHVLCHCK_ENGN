// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Grids;

/// <summary>How far the view can go beyond each side of the map, in tiles.</summary>
public sealed record MapCameraSpace
{
    /// <summary>Gets the tiles at the left.</summary>
    [DataValue("Tiles at the left.", Minimum = 0, Maximum = 50)]
    public required float Left { get; init; }

    /// <summary>Gets the tiles at the right.</summary>
    [DataValue("Tiles at the right.", Minimum = 0, Maximum = 50)]
    public required float Right { get; init; }

    /// <summary>Gets the tiles at the top.</summary>
    [DataValue("Tiles at the top.", Minimum = 0, Maximum = 50)]
    public required float Top { get; init; }

    /// <summary>Gets the tiles at the bottom.</summary>
    [DataValue("Tiles at the bottom.", Minimum = 0, Maximum = 50)]
    public required float Bottom { get; init; }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Left, 0f, 50f, nameof(Left));
        NumberCheck.ThrowIfOutside(Right, 0f, 50f, nameof(Right));
        NumberCheck.ThrowIfOutside(Top, 0f, 50f, nameof(Top));
        NumberCheck.ThrowIfOutside(Bottom, 0f, 50f, nameof(Bottom));
    }
}
