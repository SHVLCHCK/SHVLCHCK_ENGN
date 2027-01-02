// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Effects;

/// <summary>An effect of the row, and how it is shown.</summary>
internal sealed record ShownEffect
{
    [DataValue("The file from the library of SFXEDTR.", FileExtension = ".json")]
    public required string File { get; init; }

    [DataValue("How high above the ground it is, in tiles.", Minimum = 0, Maximum = 20)]
    public required float TilesUp { get; init; }

    [DataValue("How large it is. 1 is as in its file.", Minimum = 0.1, Maximum = 10)]
    public required float Size { get; init; }

    [DataValue("Whether it reaches from one block to the other, such as lightning. Without this line, it is in the middle.")]
    public bool? GoesAcross { get; init; }
}

/// <summary>The contents of <c>placeholder_effects.json</c>.</summary>
internal sealed record EffectsFile
{
    public const string FileName = "effects/placeholder_effects.json";

    public static DataFormat<EffectsFile> Format { get; } = new(
        "shown-effects", version: 1, "A row of effects between two blocks.", EffectsJson.Default.EffectsFile);

    [DataValue("The effects, in the order of the keys.")]
    public required IReadOnlyList<ShownEffect> Effects { get; init; }

    [DataValue("How long it takes until an effect that has ended begins again, in seconds.", Minimum = 0.1, Maximum = 60)]
    public required float SecondsBetween { get; init; }

    [DataValue("How far the two blocks are apart, in tiles.", Minimum = 2, Maximum = 50)]
    public required float TilesApart { get; init; }

    [DataValue("How many tiles the picture is wide and high.", Minimum = 5, Maximum = 100)]
    public required IReadOnlyList<float> ViewTiles { get; init; }

    [DataValue("The light of the evening, which the lamps of the effects make brighter.")]
    public required Color Evening { get; init; }

    [DataValue("The line at the top, where {effect} is the name of the effect, and {calm} one of the two texts below.")]
    public required string TopText { get; init; }

    [DataValue("The words for effects as they are.")]
    public required string FullText { get; init; }

    [DataValue("The words for calm effects.")]
    public required string CalmText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EffectsFile))]
internal sealed partial class EffectsJson : JsonSerializerContext;
