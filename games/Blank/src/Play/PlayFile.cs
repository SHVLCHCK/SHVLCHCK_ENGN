// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.Blank.Play;

/// <summary>The contents of <c>play.json</c>. Numbers, colors and texts of your game go here, and not into the code.</summary>
internal sealed record PlayFile
{
    public const string FileName = "play/play.json";

    public static DataFormat<PlayFile> Format { get; } = new("play", version: 1, "The place where the game is played.", PlayJson.Default.PlayFile);

    [DataValue("The line at the top.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {pause}, become keys.")]
    public required string HelpText { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PlayFile))]
internal sealed partial class PlayJson : JsonSerializerContext;
