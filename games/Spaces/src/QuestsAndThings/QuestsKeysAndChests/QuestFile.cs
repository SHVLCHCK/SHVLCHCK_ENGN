// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.QuestsAndThings.QuestsKeysAndChests;

/// <summary>
/// The contents of <c>placeholder_quest-map.json</c>. The things, chests and doors are in <c>placeholder_finds.json</c>, and the quest in
/// <c>placeholder_quests.json</c>.
/// </summary>
internal sealed record QuestFile
{
    public const string FileName = "quests-and-things/quests-keys-and-chests/placeholder_quest-map.json";
    public const string FindsFileName = "quests-and-things/quests-keys-and-chests/placeholder_finds.json";
    public const string QuestsFileName = "quests-and-things/quests-keys-and-chests/placeholder_quests.json";

    public static DataFormat<QuestFile> Format { get; } = new(
        "quest-map", version: 1, "A map with chests and doors, and what the player reads there.", QuestJson.Default.QuestFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How near the player has to be to open something, in tiles.", Minimum = 0.1, Maximum = 3)]
    public required float WithinTiles { get; init; }

    [DataValue("How long a message stays, in seconds.", Minimum = 0.5, Maximum = 60)]
    public required float SecondsOfMessage { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The words.")]
    public required QuestTexts Texts { get; init; }

    [DataValue("The sound when a chest or a door opens.", FileExtension = ".wav")]
    public required string OpenSound { get; init; }

    [DataValue("The sound when it stays shut.", FileExtension = ".wav")]
    public required string LockedSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'. Every chest and door of placeholder_finds.json has its name as a mark.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>What the player reads.</summary>
internal sealed record QuestTexts
{
    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string Help { get; init; }

    [DataValue("The line at the bottom beside something that can be opened.")]
    public required string Open { get; init; }

    [DataValue("What the player carries, where {things} is the list.")]
    public required string Carries { get; init; }

    [DataValue("After opening a chest, where {things} is what was in it.")]
    public required string Found { get; init; }

    [DataValue("After opening a door.")]
    public required string Opened { get; init; }

    [DataValue("At a chest that is open already.")]
    public required string Empty { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(QuestFile))]
internal sealed partial class QuestJson : JsonSerializerContext;
