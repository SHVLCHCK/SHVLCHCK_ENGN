// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.LevelPlans;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Levels.LevelsThatChange;

/// <summary>The contents of <c>placeholder_plan.json</c>.</summary>
internal sealed record PlanFile
{
    public const string FileName = "levels/levels-that-change/placeholder_plan.json";

    /// <summary>The mark of the tiles in a wall where a way can lead on.</summary>
    public const string Way = "way";

    public static DataFormat<PlanFile> Format { get; } = new(
        "plan", version: 1, "Rooms, and the rules for putting them together.", PlanJson.Default.PlanFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How many rooms follow each other, of which kinds, and how many ways lead on.")]
    public required LevelPlanRules Plan { get; init; }

    [DataValue("The colors of the kinds on the picture of the plan.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    [DataValue("What the characters in the rooms mean. The marks are 'player' and 'way'. Ways are solid until the plan opens them.")]
    public required IReadOnlyDictionary<string, TileEntry> Legend { get; init; }

    [DataValue("The rooms. All of them have the same size.")]
    public required IReadOnlyDictionary<string, PlanRoom> Rooms { get; init; }

    [DataValue("How high the picture of the plan above the room is, in tiles.", Minimum = 1, Maximum = 20)]
    public required float PlanTilesHigh { get; init; }

    [DataValue("The line at the top, where {number} is the number of the plan, {room} that of the room, and {count} how many were visited.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound when the player enters a room.", FileExtension = ".wav")]
    public required string EnterSound { get; init; }
}

/// <summary>One room.</summary>
internal sealed record PlanRoom
{
    [DataValue("Its kind, which is one of those in the plan.")]
    public required string Kind { get; init; }

    [DataValue("The rows from top to bottom.")]
    public required IReadOnlyList<string> Rows { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PlanFile))]
internal sealed partial class PlanJson : JsonSerializerContext;
