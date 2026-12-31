// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.MapViews;

/// <summary>
/// The contents of a <c>ground.json</c>: where the pictures of the ground and the things of a map are that is seen from the side.
/// </summary>
/// <remarks>The format is <c>schemas/side-ground.schema.json</c>.</remarks>
public sealed record SideGroundFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<SideGroundFile> Format { get; } = new(
        "side-ground",
        version: 1,
        "Where the pictures of the ground and the things of a map are that is seen from the side.",
        MapViewsJson.Default.SideGroundFile);

    /// <summary>Gets the picture with all pieces.</summary>
    [DataValue("The picture with all pieces.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets how many pixels a tile is wide and high.</summary>
    [DataValue("How many pixels a tile is wide and high.", Minimum = 4, Maximum = 256)]
    public required int PixelsPerTile { get; init; }

    /// <summary>Gets the pieces for each shape of a tile.</summary>
    [DataValue("The pieces for each shape of a tile, such as 'solid', 'ledge' or 'steepUpRight'. The map needs one for every shape in it.")]
    public required IReadOnlyDictionary<string, SideShape> Shapes { get; init; }

    /// <summary>Gets the wall at the left side of the ground.</summary>
    [DataValue("The wall at the left side of the ground.")]
    public required SidePiece Left { get; init; }

    /// <summary>Gets the wall at the right side.</summary>
    [DataValue("The wall at the right side.")]
    public required SidePiece Right { get; init; }

    /// <summary>Gets what hangs over the edge at the left side.</summary>
    [DataValue("The grass that hangs over the edge at the left side.")]
    public required SidePiece TopLeftEnd { get; init; }

    /// <summary>Gets what hangs over the edge at the right side.</summary>
    [DataValue("The grass that hangs over the edge at the right side.")]
    public required SidePiece TopRightEnd { get; init; }

    /// <summary>Gets the things that only look nice, by their marks of the map.</summary>
    [DataValue("Plants and other things that only look nice, by their marks of the map.")]
    public required IReadOnlyDictionary<string, SidePiece> Things { get; init; }
}

/// <summary>The pieces for one shape of a tile, for data files.</summary>
public sealed record SideShape
{
    /// <summary>Gets the whole tile.</summary>
    [DataValue("The whole tile.")]
    public required SidePiece Body { get; init; }

    /// <summary>Gets what grows on top, or null for nothing.</summary>
    [DataValue("The grass on top, where nothing is above it. Leave it out for none.")]
    public SidePiece? Top { get; init; }
}

/// <summary>A part of the picture, and where it belongs on a tile, for data files. All numbers are pixels.</summary>
public sealed record SidePiece
{
    /// <summary>Gets how far it is from the left side of the picture.</summary>
    [DataValue("How far it is from the left side of the picture.", Minimum = 0)]
    public required int X { get; init; }

    /// <summary>Gets how far it is from the top of the picture.</summary>
    [DataValue("How far it is from the top of the picture.", Minimum = 0)]
    public required int Y { get; init; }

    /// <summary>Gets the width of one version.</summary>
    [DataValue("The width of one version.", Minimum = 1)]
    public required int Width { get; init; }

    /// <summary>Gets the height of one version.</summary>
    [DataValue("The height of one version.", Minimum = 1)]
    public required int Height { get; init; }

    /// <summary>Gets how far its left side is to the right of the left side of the tile.</summary>
    [DataValue("How far its left side is to the right of the left side of the tile.")]
    public required int Left { get; init; }

    /// <summary>Gets how far its upper side is above the lower side of the tile.</summary>
    [DataValue("How far its upper side is above the lower side of the tile.")]
    public required int Top { get; init; }

    /// <summary>Gets how many versions stand side by side in the picture.</summary>
    [DataValue("How many versions stand side by side in the picture. Tiles beside each other show one after the other.", Minimum = 1)]
    public required int Columns { get; init; }

    /// <summary>Gets how many versions stand above each other in the picture.</summary>
    [DataValue("How many versions stand above each other in the picture.", Minimum = 1)]
    public required int Rows { get; init; }
}
