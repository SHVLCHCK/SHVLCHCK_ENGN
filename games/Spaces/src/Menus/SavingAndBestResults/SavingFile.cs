// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Menus;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Menus.SavingAndBestResults;

/// <summary>What a line of the page for saved games does.</summary>
[JsonConverter(typeof(DataEnumConverter<SavingLine>))]
internal enum SavingLine
{
    SaveFirst,
    SaveSecond,
    LoadFirst,
    LoadSecond,
    Results,
    Back,
}

/// <summary>The contents of <c>placeholder_saving.json</c>. The list of results is in <c>placeholder_records.json</c>.</summary>
internal sealed record SavingFile
{
    public const string FileName = "menus/saving-and-best-results/placeholder_saving.json";
    public const string RecordsFileName = "menus/saving-and-best-results/placeholder_records.json";

    public static DataFormat<SavingFile> Format { get; } = new(
        "saving", version: 1, "A small game that can be saved, with a list of its best results.", SavingJson.Default.SavingFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("The page for saved games. In its lines, {saved} says what is in the slot of the line.")]
    public required MenuScreen<SavingLine> Page { get; init; }

    [DataValue("What {saved} is for a used slot, where {count} is how many blocks were taken and {time} how long it took.")]
    public required string UsedText { get; init; }

    [DataValue("What {saved} is for an empty slot.")]
    public required string EmptyText { get; init; }

    [DataValue("The page with the best results.")]
    public required ResultsScreen ResultsPage { get; init; }

    [DataValue("The name above the list of results.")]
    public required string ResultsName { get; init; }

    [DataValue("The sound of taking a block.", FileExtension = ".wav")]
    public required string TakeSound { get; init; }

    [DataValue("The sound of saving and loading.", FileExtension = ".wav")]
    public required string SaveSound { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top, where {left} is how many blocks are left, and {time} how long it takes so far.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The map. The player begins at the mark 'player', and the blocks lie at 'block'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SavingFile))]
internal sealed partial class SavingJson : JsonSerializerContext;
