// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapViews;

/// <summary>
/// The contents of a <c>ground.json</c>: where the pictures of the ground, the walls and the things of a map are that is seen from above.
/// </summary>
/// <remarks>The format is <c>schemas/map-ground.schema.json</c>.</remarks>
public sealed record MapGroundFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<MapGroundFile> Format { get; } = new(
        "map-ground",
        version: 1,
        "Where the pictures of the ground, the walls and the things of a map are that is seen from above.",
        MapViewsJson.Default.MapGroundFile);

    /// <summary>Gets the picture with the grounds and the walls.</summary>
    [DataValue("The picture with the grounds and the walls.", FileExtension = ".png")]
    public required string GroundPicture { get; init; }

    /// <summary>Gets the picture with the things.</summary>
    [DataValue("The picture with the things.", FileExtension = ".png")]
    public required string ThingPicture { get; init; }

    /// <summary>Gets how many pixels a tile is wide and high.</summary>
    [DataValue("How many pixels of the pictures a tile is wide and high.", Minimum = 2, Maximum = 256)]
    public required int PixelsPerTile { get; init; }

    /// <summary>Gets after how many tiles the pattern of the usual ground repeats.</summary>
    [DataValue("After how many tiles the pattern of the usual ground repeats.", Minimum = 1, Maximum = 64)]
    public required int GroundTiles { get; init; }

    /// <summary>Gets after how many tiles the other patterns repeat.</summary>
    [DataValue("After how many tiles the other patterns repeat.", Minimum = 1, Maximum = 64)]
    public required int PatternTiles { get; init; }

    /// <summary>Gets where the usual ground is.</summary>
    [DataValue("Where the usual ground is.")]
    public required PatternPlace Ground { get; init; }

    /// <summary>Gets where the upper side of the walls is.</summary>
    [DataValue("Where the upper side of the walls is: five patterns beside each other, for the inside, the edges and the corners.")]
    public required PatternPlace WallTop { get; init; }

    /// <summary>Gets where the front of the walls is.</summary>
    [DataValue("Where the front of the walls is: two patterns beside each other, for the inside and the ends.")]
    public required PatternPlace WallFront { get; init; }

    /// <summary>Gets the other grounds, by their marks of the map.</summary>
    [DataValue("The other grounds, with their marks of the map. Each has five patterns like the walls.")]
    public required IReadOnlyDictionary<string, PatternPlace> LaidGrounds { get; init; }

    /// <summary>Gets the things, by their marks of the map.</summary>
    [DataValue("Trees and other things, with their marks of the map.")]
    public required IReadOnlyDictionary<string, MapThing> Things { get; init; }

    /// <summary>Gets the things that join each other in rows, by their marks of the map.</summary>
    [DataValue("Things that join each other in rows, such as fences, with their marks of the map. Left out, there are none.")]
    public IReadOnlyDictionary<string, MapFence>? Fences { get; init; }
}

/// <summary>How a fence looks at its corners and ends, and where it goes up and down, for data files.</summary>
public sealed record MapFence
{
    /// <summary>Gets the marks that it joins besides its own.</summary>
    [DataValue("The marks that it joins besides its own, such as the one of a gate.")]
    public required IReadOnlyList<string> Joins { get; init; }

    /// <summary>Gets the thing to draw for each set of joined sides.</summary>
    [DataValue(
        "The thing to draw for each set of joined sides. The sides are always in the order up, right, down, left, such as 'up-right' for a corner, "
            + "and 'alone' is for no side. For a set that is missing, it is the thing with the mark of the fence itself.")]
    public required IReadOnlyDictionary<string, string> Pieces { get; init; }
}

/// <summary>The upper left corner of a pattern in a picture, for data files.</summary>
public sealed record PatternPlace
{
    /// <summary>Gets the pixels from the left edge.</summary>
    [DataValue("The pixels from the left edge.", Minimum = 0)]
    public required int X { get; init; }

    /// <summary>Gets the pixels from the upper edge.</summary>
    [DataValue("The pixels from the upper edge.", Minimum = 0)]
    public required int Y { get; init; }
}

/// <summary>A thing that stands or lies on the ground, for data files.</summary>
public sealed record MapThing
{
    /// <summary>Gets where it is in the picture.</summary>
    [DataValue("Where it is in the picture.")]
    public required PicturePart Part { get; init; }

    /// <summary>Gets how many pixels of it are below its tile.</summary>
    [DataValue("How many pixels of it are below its tile.", Minimum = 0)]
    public required int Below { get; init; }

    /// <summary>Gets whether it lies flat on the ground.</summary>
    [DataValue("Whether it lies flat on the ground, so that nobody is behind it.")]
    public required bool IsFlat { get; init; }

    /// <summary>Gets the picture that it is in.</summary>
    [DataValue("The picture that it is in. Left out, it is the picture with the things.", FileExtension = ".png")]
    public string? Picture { get; init; }

    /// <summary>Gets the thing that is drawn instead where a fence goes up and down through it.</summary>
    [DataValue("The thing that is drawn instead where a fence goes up and down through it, such as a gate from the side. Left out, it always looks the same.")]
    public string? FromSide { get; init; }
}
