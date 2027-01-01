// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Numbers;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.QuestsAndThings.Upgrades;

/// <summary>The contents of <c>placeholder_upgrades.json</c>.</summary>
internal sealed record UpgradesFile
{
    public const string FileName = "quests-and-things/upgrades/placeholder_upgrades.json";

    /// <summary>The names of the numbers that the space uses.</summary>
    public const string Speed = "speed";
    public const string Reach = "reach";
    public const string Worth = "worth";

    public static DataFormat<UpgradesFile> Format { get; } = new(
        "upgrades", version: 1, "Things to collect, and upgrades that the player chooses for them.", UpgradesJson.Default.UpgradesFile);

    [DataValue("How the player walks. The speed comes from 'numbers'.")]
    public required WalkSettings Player { get; init; }

    [DataValue("The numbers that upgrades change: 'speed' in tiles per second, 'reach' in tiles, and 'worth', how much each block counts.")]
    public required IReadOnlyDictionary<string, NumberSettings> Numbers { get; init; }

    [DataValue("The upgrades.")]
    public required IReadOnlyDictionary<string, OfferedUpgrade> Upgrades { get; init; }

    [DataValue("How many blocks lie on the map.", Minimum = 1, Maximum = 20)]
    public required int BlocksLying { get; init; }

    [DataValue("How much the player collects for each upgrade.", Minimum = 1, Maximum = 100)]
    public required int WorthPerUpgrade { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The page on which the player chooses.")]
    public required ChoicePage Page { get; init; }

    [DataValue("The line at the top, where {count} is what is still missing for the next upgrade, and {owned} is what the player has.")]
    public required string TopText { get; init; }

    [DataValue("The line at the top when there is nothing left to choose.")]
    public required string AllOwnedText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {move-up}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound when the player takes a block.", FileExtension = ".wav")]
    public required string TakeSound { get; init; }

    [DataValue("The sound when the player has chosen.", FileExtension = ".wav")]
    public required string ChooseSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'. Blocks lie at the marks 'block'.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>An upgrade, and what the player reads about it.</summary>
internal sealed record OfferedUpgrade : UpgradeSettings
{
    [DataValue("What the player reads.")]
    public required string Text { get; init; }
}

/// <summary>Where the texts of the page are, in the size of the menus.</summary>
internal sealed record ChoicePage
{
    [DataValue("The large text.")]
    public required string Heading { get; init; }

    [DataValue("The text below it.")]
    public required string Note { get; init; }

    [DataValue("Where the top of the large text is.", Minimum = 0, Maximum = 10000)]
    public required float HeadingTop { get; init; }

    [DataValue("Where the top of the text below it is.", Minimum = 0, Maximum = 10000)]
    public required float NoteTop { get; init; }

    [DataValue("Where the top of the first upgrade is.", Minimum = 0, Maximum = 10000)]
    public required float ItemsTop { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(UpgradesFile))]
internal sealed partial class UpgradesJson : JsonSerializerContext;
