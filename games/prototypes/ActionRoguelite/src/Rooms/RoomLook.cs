// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Rooms;

/// <summary>How the 3D shapes of rooms look. Use it as the type of a property in a data file. A unit of the world is one tile.</summary>
internal sealed record RoomLook
{
    [DataValue("How high walls are, in tiles.", Minimum = 0.05, Maximum = 20)]
    public required float WallHeight { get; init; }

    [DataValue(
        "How high the walls are that stand between the viewer and the room, in tiles. They are the solid tiles at the lower end of each column "
            + "of the map, as long as something open is behind them.",
        Minimum = 0.05,
        Maximum = 20)]
    public required float FrontWallHeight { get; init; }

    [DataValue("The pictures of the ground, the sides of walls and their upper side. They repeat.")]
    public required RoomPictures Pictures { get; init; }

    [DataValue("How many tiles wide and high one picture is.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerPicture { get; init; }

    [DataValue("The soft darkness where the ground meets a wall.")]
    public required RoomCorners Corners { get; init; }

    [DataValue("The lighter edge around the upper side of walls, which makes their shape easy to see.")]
    public required RoomEdges Edges { get; init; }

    [DataValue("What is different at tiles with a mark in the map. The name is that of the mark, such as pillar. Other marks change nothing.")]
    public required IReadOnlyDictionary<string, RoomKind> Kinds { get; init; }

    /// <summary>Lists all pictures that a room can have.</summary>
    public IEnumerable<string> ListPictures()
    {
        IEnumerable<string?> ofKinds = Kinds.Values.SelectMany(kind => new[] { kind.Top, kind.Sides, kind.Patch?.Picture, kind.Hole?.RoundRim?.Picture });
        return new[] { Pictures.Ground, Pictures.Sides, Pictures.Top }.Concat(ofKinds.OfType<string>()).Distinct();
    }
}

/// <summary>The pictures of a room.</summary>
internal sealed record RoomPictures
{
    [DataValue("The ground.", FileExtension = ".png")]
    public required string Ground { get; init; }

    [DataValue("The sides of walls.", FileExtension = ".png")]
    public required string Sides { get; init; }

    [DataValue("The upper side of walls.", FileExtension = ".png")]
    public required string Top { get; init; }
}

/// <summary>How dark the corners of a room are.</summary>
internal sealed record RoomCorners
{
    [DataValue("How dark it is where the ground meets a wall, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float Darkness { get; init; }

    [DataValue("How far the darkness reaches over the ground and up the wall, in tiles.", Minimum = 0.01, Maximum = 1)]
    public required float Reach { get; init; }

    [DataValue("How dark the foot of a wall is on the outside of the room, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float DarknessOutside { get; init; }
}

/// <summary>The edges of walls.</summary>
internal sealed record RoomEdges
{
    [DataValue("How wide they are, in tiles.", Minimum = 0, Maximum = 0.5)]
    public required float Width { get; init; }

    [DataValue("How much darker the rest of the upper side is, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float DarknessInside { get; init; }
}

/// <summary>What is different at tiles with a certain mark. Everything that is left out stays as it is.</summary>
internal sealed record RoomKind
{
    [DataValue("How high the tile is, in tiles, such as a pillar.", Minimum = 0.05, Maximum = 20)]
    public float? Height { get; init; }

    [DataValue("A hole in the ground instead.")]
    public RoomHole? Hole { get; init; }

    [DataValue("Other ground on the same level, such as soft earth.")]
    public RoomPatch? Patch { get; init; }

    [DataValue("The ground, or the upper side of something high.", FileExtension = ".png")]
    public string? Top { get; init; }

    [DataValue("The sides.", FileExtension = ".png")]
    public string? Sides { get; init; }
}

/// <summary>A patch of other ground, with a round and uneven edge.</summary>
internal sealed record RoomPatch
{
    [DataValue("Its picture.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How uneven its edge is, from 0 for smooth.", Minimum = 0, Maximum = 0.45)]
    public required float Unevenness { get; init; }

    [DataValue("How wide its rim is, in tiles.", Minimum = 0, Maximum = 0.4)]
    public required float RimWidth { get; init; }

    [DataValue("How dark its rim is, from 0 for not at all to 1 for black.", Minimum = 0, Maximum = 1)]
    public required float RimDarkness { get; init; }
}

/// <summary>A hole in the ground.</summary>
internal sealed record RoomHole
{
    [DataValue("How deep it is, in tiles. It gets darker with the depth, and its bottom is black.", Minimum = 0.05, Maximum = 20)]
    public required float Depth { get; init; }

    [DataValue(
        "The rim of a round hole. The tiles that touch each other must then be a rectangle, and the hole fills it. Without a rim, a hole has the "
            + "corners of its tiles.")]
    public RoomRim? RoundRim { get; init; }
}

/// <summary>The rim of a round hole.</summary>
internal sealed record RoomRim
{
    [DataValue("How wide it is, in tiles.", Minimum = 0.01, Maximum = 0.45)]
    public required float Width { get; init; }

    [DataValue("How high its middle is, in tiles.", Minimum = 0, Maximum = 1)]
    public required float Height { get; init; }

    [DataValue("Its picture.", FileExtension = ".png")]
    public required string Picture { get; init; }
}
