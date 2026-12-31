// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>hall-look.json</c>: how the hall of the Landlord looks and sounds.</summary>
internal sealed record HallLookFile
{
    public const string FileName = "hall-look.json";

    public static DataFormat<HallLookFile> Format { get; } = new(
        "hall-look", version: 1, "How the hall of the Landlord looks and sounds.", GameJson.Default.HallLookFile);

    [DataValue("The walls that come out of the sides.")]
    public required PushingWallLook Walls { get; init; }

    [DataValue("The bell and the ring on the ground around it.")]
    public required StruckBellLook Bell { get; init; }

    [DataValue("The effects of what only this fight has.")]
    public required HallEffects Effects { get; init; }

    [DataValue("The sounds of what only this fight has.")]
    public required HallSounds Sounds { get; init; }

    [DataValue("His name above the bar with his stages.")]
    public required BossTitle Title { get; init; }
}

/// <summary>How the walls look that push everybody along.</summary>
internal sealed record PushingWallLook
{
    [DataValue("How high they are, in tiles. They have to be lower than the walls of the room, which hide them.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("The picture of their sides.", FileExtension = ".png")]
    public required string Sides { get; init; }

    [DataValue("The picture of their upper side.", FileExtension = ".png")]
    public required string Top { get; init; }

    [DataValue("The color of the arrows on the ground where a wall comes. An attack has another color, because a wall hurts nobody.")]
    public required Color Arrows { get; init; }

    [DataValue("How far apart the arrows are, in tiles.", Minimum = 0.2, Maximum = 10)]
    public required float ArrowsApart { get; init; }

    [DataValue("How large an arrow is, in tiles.", Minimum = 0.05, Maximum = 5)]
    public required float ArrowSize { get; init; }
}

/// <summary>How a bell looks.</summary>
internal sealed record StruckBellLook
{
    [DataValue("The picture of the bell with its rope.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How high the picture is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("How high above the ground it ends, in tiles.", Minimum = 0, Maximum = 10)]
    public required float TilesUp { get; init; }

    [DataValue("How far it swings to each side when it is struck, in degrees.", Minimum = 0, Maximum = 80)]
    public required float SwingDegrees { get; init; }

    [DataValue("The color of the ring that shows how near he has to be.")]
    public required Color Ring { get; init; }

    [DataValue("The color of the ring while a blow on the bell would daze him.")]
    public required Color RingReady { get; init; }

    [DataValue("How wide the line of the ring is, in tiles.", Minimum = 0.005, Maximum = 1)]
    public required float RingWidth { get; init; }
}

/// <summary>The effects of the hall. Each is a file from the library of SFXEDTR, or was made like one.</summary>
internal sealed record HallEffects
{
    [DataValue("When the bell is struck.", FileExtension = ".json")]
    public required string Bell { get; init; }

    [DataValue("At the foot of a wall that begins to move or stops.", FileExtension = ".json")]
    public required string WallMoves { get; init; }

    [DataValue("When a blow does nothing to him.", FileExtension = ".json")]
    public required string Blocked { get; init; }

    [DataValue("Above him while he digs. It goes with him.", FileExtension = ".json")]
    public required string Digs { get; init; }

    [DataValue("On him while the bell dazes him.", FileExtension = ".json")]
    public required string Dazed { get; init; }

    [DataValue("When he gets angrier.", FileExtension = ".json")]
    public required string NextStage { get; init; }

    [DataValue("Where he stood when he is beaten.", FileExtension = ".json")]
    public required string Won { get; init; }

    [DataValue("Where each of his clods falls apart when he is beaten.", FileExtension = ".json")]
    public required string ClodFalls { get; init; }
}

/// <summary>The sounds of the hall.</summary>
internal sealed record HallSounds
{
    [DataValue("When a wall begins to tremble.", FileExtension = ".json")]
    public required string WallComes { get; init; }

    [DataValue("When a wall stops.", FileExtension = ".json")]
    public required string WallStops { get; init; }

    [DataValue("When he is beaten.", FileExtension = ".wav")]
    public required string Won { get; init; }
}

/// <summary>A name above a bar.</summary>
internal sealed record BossTitle
{
    [DataValue("The name.")]
    public required string Text { get; init; }

    [DataValue("Where it begins, as a part of the height of the picture from the upper edge.", Minimum = 0, Maximum = 1)]
    public required float Top { get; init; }

    [DataValue("How high a line is, as a part of the height of the picture.", Minimum = 0.005, Maximum = 0.5)]
    public required float LineHeight { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }
}
