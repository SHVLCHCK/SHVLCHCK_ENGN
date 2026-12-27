// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>How <see cref="MapView"/> shows a map and moves over it. One tile is one unit.</summary>
internal sealed record MapViewSettings
{
    [DataValue("How many tiles fit between the bottom and the top of the picture.", Minimum = 3, Maximum = 100)]
    public required float ViewHeight { get; init; }

    [DataValue("How many tiles are visible from side to side at least. A narrow window shows more height for it.", Minimum = 3, Maximum = 100)]
    public required float MinimumViewWidth { get; init; }

    [DataValue("How far the view moves in one second, in tiles.", Minimum = 0.1, Maximum = 200)]
    public required float TilesPerSecond { get; init; }

    [DataValue("How long the view takes until it moves at full speed, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsToFullSpeed { get; init; }

    [DataValue("How fast the view goes to a tile that was chosen with a key, in tiles per second.", Minimum = 0.1, Maximum = 1000)]
    public required float TilesPerSecondToTile { get; init; }

    [DataValue(
        "How near to the edge of the window the mouse moves the view, as a share of the height of the window. 0 turns it off.",
        Minimum = 0,
        Maximum = 0.4)]
    public required float MouseEdge { get; init; }

    [DataValue("How many tiles stay visible around a tile that was chosen with a key.", Minimum = 0, Maximum = 20)]
    public required float SpaceAroundTile { get; init; }

    [DataValue("How far the view can go beyond the map, so that nothing of it stays below the texts and buttons.")]
    public required MapViewSpace SpaceAroundMap { get; init; }
}

/// <summary>How far the view can go beyond each side of the map, in tiles.</summary>
internal sealed record MapViewSpace
{
    [DataValue("Tiles at the left.", Minimum = 0, Maximum = 50)]
    public required float Left { get; init; }

    [DataValue("Tiles at the right.", Minimum = 0, Maximum = 50)]
    public required float Right { get; init; }

    [DataValue("Tiles at the top.", Minimum = 0, Maximum = 50)]
    public required float Top { get; init; }

    [DataValue("Tiles at the bottom.", Minimum = 0, Maximum = 50)]
    public required float Bottom { get; init; }
}
