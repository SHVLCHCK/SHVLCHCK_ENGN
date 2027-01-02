// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Story.FirstTimeTips;

/// <summary>The contents of <c>placeholder_first-time-tips.json</c>. The tips themselves are in a file of the engine beside it.</summary>
internal sealed record TipsSpaceFile
{
    public const string FileName = "story/first-time-tips/placeholder_first-time-tips.json";
    public const string TipsFileName = "story/first-time-tips/placeholder_tips.json";

    public static DataFormat<TipsSpaceFile> Format { get; } = new(
        "first-time-tips", version: 1, "A map on which the player needs tips.", TipsSpaceJson.Default.TipsSpaceFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How near something has to be to use it and to need its tip, in tiles.", Minimum = 0.5, Maximum = 20)]
    public required float WithinTiles { get; init; }

    [DataValue("The sound when something is taken or opened.", FileExtension = ".wav")]
    public required string TakeSound { get; init; }

    [DataValue("The words.")]
    public required TipsSpaceTexts Texts { get; init; }

    [DataValue("The map. The player begins at 'player'. The marks 'thing', 'door' and 'danger' need the tips with the same names.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>What the player reads.</summary>
internal sealed record TipsSpaceTexts
{
    [DataValue("The line at the top without a tip. {read} is how many were read, and {all} how many there are.")]
    public required string Top { get; init; }

    [DataValue("The line at the top when all tips were read.")]
    public required string AllRead { get; init; }

    [DataValue("The line at the top when the player wants no tips.")]
    public required string Off { get; init; }

    [DataValue("The line at the top with a tip, which is {tip}.")]
    public required string Tip { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {change}, become keys.")]
    public required string Help { get; init; }

    [DataValue("The line at the bottom when the player wants no tips.")]
    public required string HelpOff { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TipsSpaceFile))]
internal sealed partial class TipsSpaceJson : JsonSerializerContext;
