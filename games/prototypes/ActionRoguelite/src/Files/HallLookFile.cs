// 261231_code
// 261231_documentation
using Shvlchck.TrapViews;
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
