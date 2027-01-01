// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Audio;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Hearing.Voices;

/// <summary>A block that speaks.</summary>
internal sealed record Speaker
{
    [DataValue("The name in the line at the top.")]
    public required string Name { get; init; }

    [DataValue("The name of the voice in voices.json.", IsVoiceName = true)]
    public required string Voice { get; init; }

    [DataValue("The color of the block.")]
    public required Color Color { get; init; }

    [DataValue("What it says, one line after the other. It begins again after the last one.", IsSpoken = true)]
    public required IReadOnlyList<string> Lines { get; init; }
}

/// <summary>The contents of <c>placeholder_speakers.json</c>. The voices are beside it.</summary>
internal sealed record VoicesSpaceFile
{
    public const string FileName = "sound/voices/placeholder_speakers.json";

    /// <summary>The engine wants exactly this name for the file of the voice editor.</summary>
    public const string VoicesFileName = "sound/voices/voices.json";

    public const string WordsFileName = "sound/voices/placeholder_words.json";
    public const string FeelingsFileName = "sound/voices/placeholder_feelings.json";

    public static DataFormat<VoicesSpaceFile> Format { get; } = new(
        "speakers", version: 1, "A row of blocks that speak.", VoicesSpaceJson.Default.VoicesSpaceFile);

    [DataValue("Who speaks, from the left to the right.")]
    public required IReadOnlyList<Speaker> Speakers { get; init; }

    [DataValue("How much space is from one to the next, in tiles.", Minimum = 1, Maximum = 20)]
    public required float TilesBetween { get; init; }

    [DataValue("How wide and high one is, in tiles.", Minimum = 0.5, Maximum = 10)]
    public required float Tiles { get; init; }

    [DataValue("How the music gets quieter while somebody speaks. Here there is no music, but a game with some needs it.")]
    public MusicDip? MusicDip { get; init; }

    [DataValue("The line at the top, where {name}, {feeling}, {mode} and {words} are replaced. The words come as they are said.")]
    public required string TopText { get; init; }

    [DataValue("What the line calls a voice without a feeling.")]
    public required string NoFeelingText { get; init; }

    [DataValue("What the line calls voices that say words or murmur.")]
    public required string WordsText { get; init; }

    [DataValue("What the line calls voices that all murmur.")]
    public required string MurmursText { get; init; }

    [DataValue("What the line calls voices that only move the mouth.")]
    public required string SilentText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(VoicesSpaceFile))]
internal sealed partial class VoicesSpaceJson : JsonSerializerContext;
