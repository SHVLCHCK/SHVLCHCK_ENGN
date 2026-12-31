// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Moving.RunAndJump;

/// <summary>The contents of <c>placeholder_run-and-jump.json</c>. How it feels to run and jump is in <c>placeholder_feel.json</c>.</summary>
internal sealed record RunAndJumpFile
{
    public const string FileName = "moving/run-and-jump/placeholder_run-and-jump.json";
    public const string FeelFileName = "moving/run-and-jump/placeholder_feel.json";

    public static DataFormat<RunAndJumpFile> Format { get; } = new(
        "run-and-jump", version: 1, "Running and jumping on a map that is seen from the side.", RunAndJumpJson.Default.RunAndJumpFile);

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {jump}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound of a jump.", FileExtension = ".wav")]
    public required string JumpSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'. The bottom needs solid ground everywhere, because nothing ends a fall.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RunAndJumpFile))]
internal sealed partial class RunAndJumpJson : JsonSerializerContext;
