// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Inventory;
using Shvlchck.Numbers;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.QuestsAndThings.BagAndThingsToWear;

/// <summary>
/// The contents of <c>placeholder_bag-map.json</c>. The things and the grids are in <c>placeholder_things.json</c>, and how the page looks is in
/// <c>placeholder_bag-page.json</c>.
/// </summary>
internal sealed record BagFile
{
    public const string FileName = "quests-and-things/bag-and-things-to-wear/placeholder_bag-map.json";
    public const string ThingsFileName = "quests-and-things/bag-and-things-to-wear/placeholder_things.json";
    public const string PageFileName = "quests-and-things/bag-and-things-to-wear/placeholder_bag-page.json";

    /// <summary>The number that says how fast the player walks.</summary>
    public const string Speed = "speed";

    public static DataFormat<BagFile> Format { get; } = new(
        "bag-map", version: 1, "A map with things that the player puts into a bag and wears.", BagJson.Default.BagFile);

    [DataValue("How the player walks. The speed comes from 'numbers'.")]
    public required WalkSettings Player { get; init; }

    [DataValue("The numbers that change with what the player wears. 'speed' is in tiles per second.")]
    public required IReadOnlyDictionary<string, NumberSettings> Numbers { get; init; }

    [DataValue("What each thing changes while the player wears it.")]
    public required IReadOnlyDictionary<string, IReadOnlyList<NumberChange>> Worn { get; init; }

    [DataValue("The colors of the things on the map.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    [DataValue("How near the player has to be to take something or to open the chest, in tiles.", Minimum = 0.1, Maximum = 3)]
    public required float WithinTiles { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The words.")]
    public required BagTexts Texts { get; init; }

    [DataValue("The sound when the player takes or moves something.", FileExtension = ".wav")]
    public required string MoveSound { get; init; }

    [DataValue("The sound when something is not possible.", FileExtension = ".wav")]
    public required string RefusedSound { get; init; }

    [DataValue("The map. The player begins at 'player', and the chest stands at 'chest'. Things lie at the marks with their names.")]
    public required TileMapEntry Map { get; init; }

    /// <summary>Reads the file, and finds the names that do not belong together. No schema can compare two files.</summary>
    public static BagFile Load(GameData data, InventoryFile things)
    {
        BagFile file = data.Read(FileName, Format);
        string? mistake = file.Numbers.ContainsKey(Speed) ? null : $"'numbers' needs '{Speed}'.";

        foreach (string thing in file.Worn.Keys.Where(thing => !things.Things.ContainsKey(thing)))
        {
            mistake ??= $"'worn' names the thing '{thing}', which is not in {ThingsFileName}.";
        }

        foreach (string thing in things.Things.Keys.Where(thing => !file.Colors.ContainsKey(thing)))
        {
            mistake ??= $"'colors' needs a color for the thing '{thing}'.";
        }

        foreach ((string thing, IReadOnlyList<NumberChange> changes) in file.Worn)
        {
            mistake ??= UpgradesCheck.FindMistake(file.Numbers, changes) is string wrong ? $"'worn', '{thing}': {wrong}" : null;
        }

        return mistake is null ? file : throw DataMistake.In(FileName, mistake);
    }
}

/// <summary>What the player reads.</summary>
internal sealed record BagTexts
{
    [DataValue("The line at the top, where {speed} is how many tiles the player walks in a second.")]
    public required string Top { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {bag}, become keys.")]
    public required string Help { get; init; }

    [DataValue("The line at the bottom beside the chest.")]
    public required string Chest { get; init; }

    [DataValue("The line at the bottom when the bag is full.")]
    public required string NoRoom { get; init; }

    [DataValue("What the page says about a thing that changes the speed, where {speed} is the speed with only this thing.")]
    public required string Speed { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BagFile))]
internal sealed partial class BagJson : JsonSerializerContext;
