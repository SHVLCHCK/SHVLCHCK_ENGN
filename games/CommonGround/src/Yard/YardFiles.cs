// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Graphics;
using Shvlchck.Grids;

namespace Shvlchck.Games.CommonGround.Yard;

/// <summary>The contents of <c>yard/look.json</c>: how the yard looks and sounds. The rules are in the two files of the battle.</summary>
internal sealed record YardLook
{
    public const string FileName = "yard/look.json";

    public static DataFormat<YardLook> Format { get; } = new(
        "yard-look", version: 1, "How the yard looks and sounds.", YardJson.Default.YardLook);

    [DataValue("How many tiles the picture shows from left to right at least.", Minimum = 4, Maximum = 100)]
    public required float ViewTilesWide { get; init; }

    [DataValue("How many tiles it shows from top to bottom.", Minimum = 4, Maximum = 100)]
    public required float ViewTilesHigh { get; init; }

    [DataValue("How far the map is above the middle of the picture, in tiles, because there is more text below it.", Minimum = -20, Maximum = 20)]
    public required float MapTilesUp { get; init; }

    [DataValue("How the tile moves that is pointed at while a direction is held.")]
    public required GridPointerSettings Pointing { get; init; }

    [DataValue("What stands or lies on the tiles, by their characters in battle.json. The names are in ground/ground.json. A closed tile without one is a wall.")]
    public required IReadOnlyDictionary<string, string> Things { get; init; }

    [DataValue("Everybody who fights, by their names in fighters.json.")]
    public required IReadOnlyDictionary<string, BattleFigure> Figures { get; init; }

    [DataValue("The conditions, by their names in fighters.json.")]
    public required IReadOnlyDictionary<string, BattleConditionLook> Conditions { get; init; }

    [DataValue("How long everything takes.")]
    public required BattleTimes Seconds { get; init; }

    [DataValue("The colors of the signs on the ground and above the heads.")]
    public required YardColors Colors { get; init; }

    [DataValue("The sounds.")]
    public required YardSounds Sounds { get; init; }

    [DataValue("The texts.")]
    public required BattleTexts Texts { get; init; }
}

/// <summary>The colors of the signs.</summary>
internal sealed record YardColors
{
    [DataValue("Where the chosen one can go.")]
    public required Color Place { get; init; }

    [DataValue("The way there.")]
    public required Color Way { get; init; }

    [DataValue("The edge of the tile that is pointed at.")]
    public required Color Pointer { get; init; }

    [DataValue("The edge around the chosen one.")]
    public required Color Chosen { get; init; }

    [DataValue("The edge around whoever the action can get at.")]
    public required Color Target { get; init; }

    [DataValue("The edge where somebody would be pushed to, and the health that would be lost.")]
    public required Color Foreseen { get; init; }

    [DataValue("Health of the villagers.")]
    public required Color HeroHealth { get; init; }

    [DataValue("Health of the others.")]
    public required Color EnemyHealth { get; init; }

    [DataValue("Health that is lost.")]
    public required Color LostHealth { get; init; }
}

/// <summary>The sounds of the yard.</summary>
internal sealed record YardSounds
{
    [DataValue("When an action begins, by its name.")]
    public required IReadOnlyDictionary<string, string> Actions { get; init; }

    [DataValue("When something happens to somebody, by what it is, such as 'lostHealth'.")]
    public required IReadOnlyDictionary<string, string> Events { get; init; }

    [DataValue("When the battle is won.", FileExtension = ".wav")]
    public required string Won { get; init; }

    [DataValue("When it is lost.", FileExtension = ".wav")]
    public required string Lost { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(YardLook))]
internal sealed partial class YardJson : JsonSerializerContext;
