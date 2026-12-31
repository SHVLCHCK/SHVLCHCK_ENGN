// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>fight/upgrades.json</c>: the upgrades, and the numbers that they and the things she wears change.</summary>
internal sealed record UpgradesFile
{
    public const string FileName = "fight/upgrades.json";

    public static DataFormat<UpgradesFile> Format { get; } = new(
        "upgrades", version: 1, "What the heroine can choose after a fight.", GameJson.Default.UpgradesFile);

    [DataValue("How many upgrades she can choose from.", Minimum = 1, Maximum = 4)]
    public required int Choices { get; init; }

    [DataValue("How many seconds after the last enemy is beaten the choice opens.", Minimum = 0, Maximum = 10)]
    public required float SecondsUntilChoice { get; init; }

    [DataValue("Which swing that hits shakes the ground, such as 5 for every fifth.", Minimum = 1, Maximum = 100)]
    public required int SwingsUntilShake { get; init; }

    [DataValue("How long it takes until the bees in her apron fly out again, in seconds.", Minimum = 0.1, Maximum = 60)]
    public required float SecondsBetweenBees { get; init; }

    [DataValue("How long it takes from one fire to the next while she rolls, in seconds.", Minimum = 0.01, Maximum = 10)]
    public required float SecondsBetweenFires { get; init; }

    [DataValue("How far a spark can jump, in tiles.", Minimum = 0.5, Maximum = 20)]
    public required float TilesToNextSpark { get; init; }

    [DataValue("The numbers that upgrades and worn things change. The game needs exactly these names, and says so when one is missing.")]
    public required IReadOnlyDictionary<string, ShownNumber> Numbers { get; init; }

    [DataValue("The upgrades, by names of your own, such as 'longer-handle'. A saved night remembers these names.")]
    public required IReadOnlyDictionary<string, UpgradeEntry> Upgrades { get; init; }
}

/// <summary>A number that upgrades change, and how a card shows it.</summary>
internal sealed record ShownNumber : NumberSettings
{
    [DataValue("What a card calls the number, such as 'Reach'.")]
    public required string Word { get; init; }

    [DataValue("What it is called where nothing else says what it belongs to, such as 'Shaken ground'. Leave it out when the word is clear by itself.")]
    public string? LongWord { get; init; }

    [DataValue(
        "How a card shows it: 'share' as a part of 100 %, 'count' as a whole number, 'seconds' and 'tiles' with their unit, 'hearts' together with "
            + "the hearts that she always has, and 'yesNo' as a word, where anything above 0 is a yes.")]
    public required NumberKind Shown { get; init; }

    [DataValue("Whether less of it is better, such as the time for a swing. Leave it out for no.")]
    public bool? LessIsBetter { get; init; }
}

/// <summary>How a number is written.</summary>
[JsonConverter(typeof(DataEnumConverter<NumberKind>))]
internal enum NumberKind
{
    Share,
    Count,
    Seconds,
    Tiles,
    Hearts,
    YesNo,
}

/// <summary>One upgrade.</summary>
internal sealed record UpgradeEntry
{
    [DataValue("The name on the card.")]
    public required string Name { get; init; }

    [DataValue("One sentence that says what it does.")]
    public required string Sentence { get; init; }

    [DataValue("The picture on the card.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How often she can choose it in one night. Each time counts more.", Minimum = 1, Maximum = 20)]
    public required int Most { get; init; }

    [DataValue("The tools for which it is useful, by their names in heroine.json. Leave it out for all.")]
    public IReadOnlyList<string>? Tools { get; init; }

    [DataValue("The jars for which it is useful, by their names in heroine.json. Leave it out for all.")]
    public IReadOnlyList<string>? Jars { get; init; }

    [DataValue("What it does to the numbers.")]
    public required IReadOnlyList<NumberChange> Changes { get; init; }
}
