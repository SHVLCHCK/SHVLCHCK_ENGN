// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.RaceViews;

/// <summary>How a <see cref="TrackMap"/> looks, for data files. The sizes are for a window of 1280 by 720, and grow with it.</summary>
public sealed record TrackMapLook
{
    /// <summary>Gets the length of the longer side.</summary>
    [DataValue("The length of the longer side of the map.", Minimum = 20, Maximum = 2000)]
    public required float Size { get; init; }

    /// <summary>Gets how far it is from the left and the lower edge of the window.</summary>
    [DataValue("How far the map is from the left and the lower edge of the window.", Minimum = 0, Maximum = 1000)]
    public required float Margin { get; init; }

    /// <summary>Gets how wide the road is on the map.</summary>
    [DataValue("How wide the road is on the map.", Minimum = 1, Maximum = 100)]
    public required float RoadWidth { get; init; }

    /// <summary>Gets how wide the edge around the road is.</summary>
    [DataValue("How wide the edge around the road is.", Minimum = 0, Maximum = 100)]
    public required float EdgeWidth { get; init; }

    /// <summary>Gets the size of the dots for the cars.</summary>
    [DataValue("The size of the dot for a car.", Minimum = 1, Maximum = 100)]
    public required float DotSize { get; init; }

    /// <summary>Gets the size of the player's dot, together with its ring.</summary>
    [DataValue("The size of the player's dot, together with its ring.", Minimum = 1, Maximum = 100)]
    public required float PlayerDotSize { get; init; }

    /// <summary>Gets the color of the road.</summary>
    [DataValue("The color of the road.")]
    public required Color Road { get; init; }

    /// <summary>Gets the color of the edge around the road.</summary>
    [DataValue("The color of the edge around the road.")]
    public required Color Edge { get; init; }

    /// <summary>Gets the color of the start line.</summary>
    [DataValue("The color of the start line.")]
    public required Color StartLine { get; init; }

    /// <summary>Gets the color of the ring around the player's dot.</summary>
    [DataValue("The color of the ring around the player's dot.")]
    public required Color PlayerRing { get; init; }

    /// <summary>A file was checked by its schema already, but a look can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Size, 20f, 2000f, nameof(Size));
        NumberCheck.ThrowIfOutside(Margin, 0f, 1000f, nameof(Margin));
        NumberCheck.ThrowIfOutside(RoadWidth, 1f, 100f, nameof(RoadWidth));
        NumberCheck.ThrowIfOutside(EdgeWidth, 0f, 100f, nameof(EdgeWidth));
        NumberCheck.ThrowIfOutside(DotSize, 1f, 100f, nameof(DotSize));
        NumberCheck.ThrowIfOutside(PlayerDotSize, 1f, 100f, nameof(PlayerDotSize));
    }
}
