// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Games.Spaces.Fights.OnAGrid;

/// <summary>
/// The contents of <c>placeholder_grid-fight.json</c>. Everybody who fights is in <c>placeholder_fighters.json</c>, and the map with the aim in
/// <c>placeholder_battle.json</c>.
/// </summary>
internal sealed record GridFightFile
{
    public const string FileName = "fights/on-a-grid/placeholder_grid-fight.json";
    public const string FightersFileName = "fights/on-a-grid/placeholder_fighters.json";
    public const string BattleFileName = "fights/on-a-grid/placeholder_battle.json";

    public static DataFormat<GridFightFile> Format { get; } = new(
        "grid-fight", version: 1, "How a battle in turns is shown, and what the player reads.", GridFightJson.Default.GridFightFile);

    [DataValue("How often the chosen tile moves on while a key is held.")]
    public required GridPointerSettings Pointing { get; init; }

    [DataValue("How long it takes to go one tile, in seconds.", Minimum = 0.02, Maximum = 2)]
    public required float SecondsPerTile { get; init; }

    [DataValue("How long everything else is shown, in seconds, such as a strike.", Minimum = 0.05, Maximum = 5)]
    public required float SecondsPerAction { get; init; }

    [DataValue("How much room is above and below the map, in tiles.", Minimum = 0, Maximum = 10)]
    public required float TilesAround { get; init; }

    [DataValue("The names of the attacks on the screen, by their names in the file of the fighters.")]
    public required IReadOnlyDictionary<string, string> AttackNames { get; init; }

    [DataValue("The words.")]
    public required GridFightTexts Texts { get; init; }

    [DataValue("The sound of a strike or a shot, by the name of the attack.")]
    public required IReadOnlyDictionary<string, string> AttackSounds { get; init; }

    [DataValue("The sound when somebody loses health.", FileExtension = ".wav")]
    public required string HitSound { get; init; }

    [DataValue("The sound when somebody is beaten.", FileExtension = ".wav")]
    public required string BeatenSound { get; init; }
}

/// <summary>What the player reads.</summary>
internal sealed record GridFightTexts
{
    [DataValue("The line at the top in the player's turn. {round} and {last} are numbers.")]
    public required string YourTurn { get; init; }

    [DataValue("The line at the top in the turn of the red blocks.")]
    public required string TheirTurn { get; init; }

    [DataValue("The line at the top when the red blocks are beaten.")]
    public required string Won { get; init; }

    [DataValue("The line at the top when the red blocks won.")]
    public required string Lost { get; init; }

    [DataValue("The second line at the top, with the chosen {attack}.")]
    public required string Attack { get; init; }

    [DataValue("The same line while somebody would lose health, which is {damage}.")]
    public required string AttackWithDamage { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {choose}, become keys.")]
    public required string Help { get; init; }

    [DataValue("The line at the bottom when the battle is over.")]
    public required string HelpAtEnd { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GridFightFile))]
internal sealed partial class GridFightJson : JsonSerializerContext;
