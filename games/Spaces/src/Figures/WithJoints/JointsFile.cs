// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Figures.WithJoints;

/// <summary>
/// The contents of <c>placeholder_joints.json</c>. The figure is in <c>placeholder_person.json</c>, and what it can do is in
/// <c>placeholder_movements.json</c>.
/// </summary>
internal sealed record JointsFile
{
    public const string FileName = "figures/with-joints/placeholder_joints.json";
    public const string FigureFileName = "figures/with-joints/placeholder_person.json";
    public const string MovementsFileName = "figures/with-joints/placeholder_movements.json";

    public static DataFormat<JointsFile> Format { get; } = new(
        "joints", version: 1, "A room with a figure that has joints.", JointsJson.Default.JointsFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How high the figure is, in tiles.", Minimum = 0.1, Maximum = 10)]
    public required float TilesHigh { get; init; }

    [DataValue("From which speed on the figure walks, in tiles per second.", Minimum = 0, Maximum = 10)]
    public required float WalksFrom { get; init; }

    [DataValue("The line at the top, where {below} is the movement that goes on, and {over} the one over it.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The room, seen from above. The player begins at the mark 'player'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(JointsFile))]
internal sealed partial class JointsJson : JsonSerializerContext;
