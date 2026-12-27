// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Grids;

/// <summary>How <see cref="MapCamera"/> shows a map and moves over it. One tile is one unit. It can be a part of a data file.</summary>
public sealed record MapCameraSettings
{
    /// <summary>Gets how many tiles fit between the bottom and the top of the picture.</summary>
    [DataValue("How many tiles fit between the bottom and the top of the picture.", Minimum = 3, Maximum = 100)]
    public required float ViewHeight { get; init; }

    /// <summary>Gets how many tiles are visible from side to side at least. A narrow window shows more height for it.</summary>
    [DataValue("How many tiles are visible from side to side at least. A narrow window shows more height for it.", Minimum = 3, Maximum = 100)]
    public required float MinimumViewWidth { get; init; }

    /// <summary>Gets how far the view moves in one second, in tiles.</summary>
    [DataValue("How far the view moves in one second, in tiles.", Minimum = 0.1, Maximum = 200)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets how long the view takes until it moves at full speed, in seconds.</summary>
    [DataValue("How long the view takes until it moves at full speed, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsToFullSpeed { get; init; }

    /// <summary>Gets how fast the view goes to a tile that was chosen with a key, in tiles per second.</summary>
    [DataValue("How fast the view goes to a tile that was chosen with a key, in tiles per second.", Minimum = 0.1, Maximum = 1000)]
    public required float TilesPerSecondToTile { get; init; }

    /// <summary>Gets how near to the edge of the window the mouse moves the view, as a share of the height of the window. 0 turns it off.</summary>
    [DataValue(
        "How near to the edge of the window the mouse moves the view, as a share of the height of the window. 0 turns it off.",
        Minimum = 0,
        Maximum = 0.4)]
    public required float MouseEdge { get; init; }

    /// <summary>Gets how many tiles stay visible around a tile that was chosen with a key.</summary>
    [DataValue("How many tiles stay visible around a tile that was chosen with a key.", Minimum = 0, Maximum = 20)]
    public required float SpaceAroundTile { get; init; }

    /// <summary>Gets how far the view can go beyond the map, so that nothing of it stays below the texts and buttons.</summary>
    [DataValue("How far the view can go beyond the map, so that nothing of it stays below the texts and buttons.")]
    public required MapCameraSpace SpaceAroundMap { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(ViewHeight, 3f, 100f, nameof(ViewHeight));
        NumberCheck.ThrowIfOutside(MinimumViewWidth, 3f, 100f, nameof(MinimumViewWidth));
        NumberCheck.ThrowIfOutside(TilesPerSecond, 0.1f, 200f, nameof(TilesPerSecond));
        NumberCheck.ThrowIfOutside(SecondsToFullSpeed, 0f, 5f, nameof(SecondsToFullSpeed));
        NumberCheck.ThrowIfOutside(TilesPerSecondToTile, 0.1f, 1000f, nameof(TilesPerSecondToTile));
        NumberCheck.ThrowIfOutside(MouseEdge, 0f, 0.4f, nameof(MouseEdge));
        NumberCheck.ThrowIfOutside(SpaceAroundTile, 0f, 20f, nameof(SpaceAroundTile));
        ArgumentNullException.ThrowIfNull(SpaceAroundMap);
        SpaceAroundMap.ThrowIfWrong();
    }
}
