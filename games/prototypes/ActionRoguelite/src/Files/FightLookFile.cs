// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.GroundSigns;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>fight-look.json</c>: how the fight looks and feels.</summary>
internal sealed record FightLookFile
{
    public const string FileName = "fight-look.json";

    public static DataFormat<FightLookFile> Format { get; } = new(
        "fight-look", version: 1, "How the fight looks and feels.", GameJson.Default.FightLookFile);

    [DataValue("The figures of the enemies, by their names in fight/enemies.json. Their movements have the names of their moves.")]
    public required IReadOnlyDictionary<string, FigureEntry> Enemies { get; init; }

    [DataValue("How those who attack stand out from the others.")]
    public required CrowdLook Crowd { get; init; }

    [DataValue("The signs on the ground that show what an attack will hit.")]
    public required SignLook Signs { get; init; }

    [DataValue("How her swings look, by the names of their moves.")]
    public required IReadOnlyDictionary<string, SwingLook> Swings { get; init; }

    [DataValue("Everything that flies, by the names of the shots in fight/moves.json.")]
    public required IReadOnlyDictionary<string, ShotLook> Shots { get; init; }

    [DataValue("Everything that lies on the ground for a while, by the names of the clouds in fight/moves.json.")]
    public required IReadOnlyDictionary<string, CloudLook> Clouds { get; init; }

    [DataValue("The effects of everything else.")]
    public required FightEffects Effects { get; init; }

    [DataValue("The holes that she digs.")]
    public required HoleLook Holes { get; init; }

    [DataValue("The walls that break.")]
    public required SoftWallLook SoftWalls { get; init; }
}

/// <summary>How somebody who attacks stands out.</summary>
internal sealed record CrowdLook
{
    [DataValue("The color by which everybody is multiplied who does not attack.")]
    public required Color Tint { get; init; }

    [DataValue("The color of the line around whoever attacks.")]
    public required Color AttackerLine { get; init; }

    [DataValue("How wide that line is, in tiles.", Minimum = 0.001, Maximum = 1)]
    public required float AttackerLineWidth { get; init; }
}

/// <summary>How one of her swings looks.</summary>
internal sealed record SwingLook
{
    [DataValue("The effect with the band behind the blade.", FileExtension = ".json")]
    public required string Band { get; init; }

    [DataValue("True when the band lies flat above exactly the ground that the swing hits. Otherwise it follows the blade.")]
    public required bool IsFlat { get; init; }

    [DataValue("An effect at the blade in the moment in which the swing hits.", FileExtension = ".json")]
    public string? AtBlade { get; init; }
}

/// <summary>How something looks that flies.</summary>
internal sealed record ShotLook
{
    [DataValue("Its picture, which flies to the right.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How long the longer side of the picture is, in tiles.", Minimum = 0.02, Maximum = 5)]
    public required float PictureTiles { get; init; }

    [DataValue("How high above the ground it flies, in tiles.", Minimum = 0, Maximum = 5)]
    public required float TilesUp { get; init; }

    [DataValue("Whether the picture turns to where it flies. Otherwise it only looks to the left or to the right.")]
    public required bool Turns { get; init; }

    [DataValue("How many times it turns over in each second, such as a chair. Leave it out for something that does not.", Minimum = 0, Maximum = 20)]
    public float? SpinsPerSecond { get; init; }

    [DataValue("Whether light and shadow fall on it. Something that glows says no.")]
    public required bool IsLit { get; init; }

    [DataValue("The sound when it is sent off.", FileExtension = ".wav")]
    public string? Sound { get; init; }

    [DataValue("The effect where it hits somebody, instead of the usual one.", FileExtension = ".json")]
    public string? Hit { get; init; }

    [DataValue("The effect where it ends, such as a chair that breaks.", FileExtension = ".json")]
    public string? Ends { get; init; }
}

/// <summary>How something looks that lies on the ground.</summary>
internal sealed record CloudLook
{
    [DataValue("The color of the ground, which gets weaker to the edge.")]
    public required Color Color { get; init; }

    [DataValue("An effect when it is there. It grows with how far the cloud reaches.", FileExtension = ".json")]
    public required string Effect { get; init; }

    [DataValue("How far that effect reaches as it is in its file, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float EffectTiles { get; init; }
}

/// <summary>The effects of a fight. Each is a file from the library of SFXEDTR.</summary>
internal sealed record FightEffects
{
    [DataValue("Once for each swing that hits somebody, at the first one.", FileExtension = ".json")]
    public required string Blow { get; init; }

    [DataValue("On everybody who is hit.", FileExtension = ".json")]
    public required string Flash { get; init; }

    [DataValue("The number over somebody who has more than one heart.", FileExtension = ".json")]
    public required string Damage { get; init; }

    [DataValue("When an enemy of earth is beaten, and when somebody comes out of the ground.", FileExtension = ".json")]
    public required string Crumbs { get; init; }

    [DataValue("When she is hit.", FileExtension = ".json")]
    public required string HeroineHit { get; init; }

    [DataValue("When an enemy strikes the ground.", FileExtension = ".json")]
    public required string Slam { get; init; }

    [DataValue("When the ground shakes around a place. It grows with how far the blow reaches.", FileExtension = ".json")]
    public required string Shock { get; init; }

    [DataValue("How far that effect reaches as it is in its file, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float ShockTiles { get; init; }

    [DataValue("When she digs a hole.", FileExtension = ".json")]
    public required string Dig { get; init; }

    [DataValue("When she picks up a heart.", FileExtension = ".json")]
    public required string Heart { get; init; }

    [DataValue("When she picks up a brick.", FileExtension = ".json")]
    public required string Brick { get; init; }

    [DataValue("On her, when she rolls.", FileExtension = ".json")]
    public required string Roll { get; init; }

    [DataValue("Where she falls when she has no hearts left.", FileExtension = ".json")]
    public required string Falls { get; init; }

    [DataValue("When a soft wall is hit and does not break yet.", FileExtension = ".json")]
    public required string WallHit { get; init; }

    [DataValue("When a soft wall breaks.", FileExtension = ".json")]
    public required string WallBreaks { get; init; }

    [DataValue("The marks of her feet in soft ground.", FileExtension = ".json")]
    public required string Footprints { get; init; }
}

/// <summary>How the holes look that she digs.</summary>
internal sealed record HoleLook
{
    [DataValue("The picture of the soil around it.", FileExtension = ".png")]
    public required string Rim { get; init; }

    [DataValue("How wide the soil around it is, in tiles.", Minimum = 0.01, Maximum = 1)]
    public required float RimWidth { get; init; }

    [DataValue("How high that soil is, in tiles.", Minimum = 0, Maximum = 1)]
    public required float RimHeight { get; init; }

    [DataValue("The color inside at its edge. It gets darker to the middle.")]
    public required Color Inside { get; init; }

    [DataValue("How many seconds it takes to open or to close.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsToOpen { get; init; }
}

/// <summary>How the walls look that break.</summary>
internal sealed record SoftWallLook
{
    [DataValue("Their picture.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How high they are, in tiles.", Minimum = 0.05, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("The color of the inside of their pieces.")]
    public required Color Inside { get; init; }

    [DataValue("Into how many pieces each tile breaks.", Minimum = 2, Maximum = 40)]
    public required int Pieces { get; init; }
}
