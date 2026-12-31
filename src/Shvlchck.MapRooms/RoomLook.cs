// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.MapRooms;

/// <summary>How the 3D shapes of rooms look. Use it as the type of a property in a data file. A unit of the world is one tile.</summary>
public sealed record RoomLook
{
    /// <summary>Gets how high walls are, in tiles.</summary>
    [DataValue("How high walls are, in tiles.", Minimum = 0.05, Maximum = 20)]
    public required float WallHeight { get; init; }

    /// <summary>Gets how high the walls between the viewer and the room are, in tiles.</summary>
    [DataValue(
        "How high the walls are that stand between the viewer and the room, in tiles. They are the solid tiles at the lower end of each column "
            + "of the map, as long as something open is behind them.",
        Minimum = 0.05,
        Maximum = 20)]
    public required float FrontWallHeight { get; init; }

    /// <summary>Gets the pictures of the ground and the walls.</summary>
    [DataValue("The pictures of the ground, the sides of walls and their upper side. They repeat.")]
    public required RoomPictures Pictures { get; init; }

    /// <summary>Gets how many tiles wide and high one picture is.</summary>
    [DataValue("How many tiles wide and high one picture is.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerPicture { get; init; }

    /// <summary>Gets the soft darkness where the ground meets a wall.</summary>
    [DataValue("The soft darkness where the ground meets a wall.")]
    public required RoomCorners Corners { get; init; }

    /// <summary>Gets the lighter edge around the upper side of walls.</summary>
    [DataValue("The lighter edge around the upper side of walls, which makes their shape easy to see.")]
    public required RoomEdges Edges { get; init; }

    /// <summary>Gets what is different at tiles with a mark, by the name of the mark.</summary>
    [DataValue("What is different at tiles with a mark in the map. The name is that of the mark, such as pillar. Other marks change nothing.")]
    public required IReadOnlyDictionary<string, RoomKind> Kinds { get; init; }

    /// <summary>Lists all pictures that a room can have, for <see cref="PictureShelf.Prepare"/>.</summary>
    /// <returns>The names of the pictures, each once.</returns>
    public IEnumerable<string> ListPictures()
    {
        IEnumerable<string?> ofKinds = Kinds.Values.SelectMany(kind => new[] { kind.Top, kind.Sides, kind.Patch?.Picture, kind.Hole?.RoundRim?.Picture });
        return new[] { Pictures.Ground, Pictures.Sides, Pictures.Top }.Concat(ofKinds.OfType<string>()).Distinct();
    }
}

/// <summary>The pictures of a room.</summary>
public sealed record RoomPictures
{
    /// <summary>Gets the picture of the ground.</summary>
    [DataValue("The ground.", FileExtension = ".png")]
    public required string Ground { get; init; }

    /// <summary>Gets the picture of the sides of walls.</summary>
    [DataValue("The sides of walls.", FileExtension = ".png")]
    public required string Sides { get; init; }

    /// <summary>Gets the picture of the upper side of walls.</summary>
    [DataValue("The upper side of walls.", FileExtension = ".png")]
    public required string Top { get; init; }
}

/// <summary>How dark the corners of a room are.</summary>
public sealed record RoomCorners
{
    /// <summary>Gets how dark it is where the ground meets a wall, from 0 to 1.</summary>
    [DataValue("How dark it is where the ground meets a wall, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float Darkness { get; init; }

    /// <summary>Gets how far the darkness reaches, in tiles.</summary>
    [DataValue("How far the darkness reaches over the ground and up the wall, in tiles.", Minimum = 0.01, Maximum = 1)]
    public required float Reach { get; init; }

    /// <summary>Gets how dark the foot of a wall is on the outside of the room, from 0 to 1.</summary>
    [DataValue("How dark the foot of a wall is on the outside of the room, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float DarknessOutside { get; init; }
}

/// <summary>The edges of walls.</summary>
public sealed record RoomEdges
{
    /// <summary>Gets how wide the edges are, in tiles.</summary>
    [DataValue("How wide they are, in tiles.", Minimum = 0, Maximum = 0.5)]
    public required float Width { get; init; }

    /// <summary>Gets how much darker the rest of the upper side is, from 0 to 1.</summary>
    [DataValue("How much darker the rest of the upper side is, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float DarknessInside { get; init; }
}

/// <summary>What is different at tiles with a certain mark. Everything that is left out stays as it is.</summary>
public sealed record RoomKind
{
    /// <summary>Gets how high the tile is, in tiles, or null for as high as without the mark.</summary>
    [DataValue("How high the tile is, in tiles, such as a pillar.", Minimum = 0.05, Maximum = 20)]
    public float? Height { get; init; }

    /// <summary>Gets the hole that is there, or null.</summary>
    [DataValue("A hole in the ground instead.")]
    public RoomHole? Hole { get; init; }

    /// <summary>Gets the other ground, or null.</summary>
    [DataValue("Other ground on the same level, such as soft earth.")]
    public RoomPatch? Patch { get; init; }

    /// <summary>Gets the picture of the ground or the upper side, or null for the usual one.</summary>
    [DataValue("The ground, or the upper side of something high.", FileExtension = ".png")]
    public string? Top { get; init; }

    /// <summary>Gets the picture of the sides, or null for the usual one.</summary>
    [DataValue("The sides.", FileExtension = ".png")]
    public string? Sides { get; init; }
}

/// <summary>A patch of other ground, with a round and uneven edge.</summary>
public sealed record RoomPatch
{
    /// <summary>Gets the picture of the patch.</summary>
    [DataValue("Its picture.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets how uneven its edge is.</summary>
    [DataValue("How uneven its edge is, from 0 for smooth.", Minimum = 0, Maximum = 0.45)]
    public required float Unevenness { get; init; }

    /// <summary>Gets how wide its rim is, in tiles.</summary>
    [DataValue("How wide its rim is, in tiles.", Minimum = 0, Maximum = 0.4)]
    public required float RimWidth { get; init; }

    /// <summary>Gets how dark its rim is, from 0 to 1.</summary>
    [DataValue("How dark its rim is, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float RimDarkness { get; init; }
}

/// <summary>A hole in the ground.</summary>
public sealed record RoomHole
{
    /// <summary>Gets how deep the hole is, in tiles.</summary>
    [DataValue("How deep it is, in tiles. It gets darker with the depth, and its bottom is black.", Minimum = 0.05, Maximum = 20)]
    public required float Depth { get; init; }

    /// <summary>Gets the rim of a round hole, or null for a hole with the corners of its tiles.</summary>
    [DataValue(
        "The rim of a round hole. The tiles that touch each other must then be a rectangle, and the hole fills it. Without a rim, a hole has the "
            + "corners of its tiles.")]
    public RoomRim? RoundRim { get; init; }
}

/// <summary>The rim of a round hole.</summary>
public sealed record RoomRim
{
    /// <summary>Gets how wide the rim is, in tiles.</summary>
    [DataValue("How wide it is, in tiles.", Minimum = 0.01, Maximum = 0.45)]
    public required float Width { get; init; }

    /// <summary>Gets how high its middle is, in tiles.</summary>
    [DataValue("How high its middle is, in tiles.", Minimum = 0, Maximum = 1)]
    public required float Height { get; init; }

    /// <summary>Gets its picture.</summary>
    [DataValue("Its picture.", FileExtension = ".png")]
    public required string Picture { get; init; }
}
