// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.BattleViews;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>look.json</c>: how the battle looks and sounds. The rules are in <c>battle.json</c> and <c>fighters.json</c>.</summary>
internal sealed record BarnLook
{
    public const string FileName = "look.json";

    public static DataFormat<BarnLook> Format { get; } = new(
        "barn-look", version: 1, "How the battle looks and sounds.", BarnJson.Default.BarnLook);

    [DataValue("How the battle looks. The names of 'things' are in ground.json.")]
    public required BattleLook Battle { get; init; }

    [DataValue("How the tile moves that is pointed at while a direction is held.")]
    public required GridPointerSettings Pointing { get; init; }

    [DataValue("The sounds.")]
    public required BattleSoundSettings Sounds { get; init; }

    [DataValue("The texts.")]
    public required BattleTexts Texts { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BarnLook))]
internal sealed partial class BarnJson : JsonSerializerContext;
