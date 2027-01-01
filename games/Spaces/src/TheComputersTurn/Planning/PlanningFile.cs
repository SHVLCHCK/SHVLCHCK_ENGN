// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.TileMaps;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Games.Spaces.TheComputersTurn.Planning;

/// <summary>The contents of <c>placeholder_planning.json</c>.</summary>
internal sealed record PlanningFile
{
    public const string FileName = "the-computers-turn/planning/placeholder_planning.json";

    public static DataFormat<PlanningFile> Format { get; } = new(
        "planning", version: 1, "A small board game against the computer.", PlanningJson.Default.PlanningFile);

    [DataValue("How many steps each side has in a turn.", Minimum = 1, Maximum = 10)]
    public required int StepsPerTurn { get; init; }

    [DataValue("How much the computer compares.")]
    public required TurnPlannerSettings Computer { get; init; }

    [DataValue("How many situations it looks at in one step of the game, so that the picture never stops.", Minimum = 1, Maximum = 100000)]
    public required int SituationsPerStep { get; init; }

    [DataValue("How long each step of the computer shows, in seconds.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsPerMove { get; init; }

    [DataValue("The words.")]
    public required PlanningTexts Texts { get; init; }

    [DataValue("The sound when somebody takes a block.", FileExtension = ".wav")]
    public required string TakeSound { get; init; }

    [DataValue("The board, with at most 64 tiles. The sides begin at the marks 'player' and 'computer', and blocks lie at 'block'.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>What the player reads. All lines at the top know {own}, {other} and {steps}.</summary>
internal sealed record PlanningTexts
{
    [DataValue("The line at the top in the turn of the player.")]
    public required string OwnTurn { get; init; }

    [DataValue("The line at the top while the computer thinks or moves.")]
    public required string OtherTurn { get; init; }

    [DataValue("The line at the top when the player has won.")]
    public required string Won { get; init; }

    [DataValue("The line at the top when the computer has won.")]
    public required string Lost { get; init; }

    [DataValue("The line at the top when both have the same.")]
    public required string Even { get; init; }

    [DataValue("The line at the bottom. {looked} is how many situations the computer looked at. Names of actions in braces become keys.")]
    public required string Help { get; init; }

    [DataValue("The line at the bottom after the end.")]
    public required string Again { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PlanningFile))]
internal sealed partial class PlanningJson : JsonSerializerContext;
