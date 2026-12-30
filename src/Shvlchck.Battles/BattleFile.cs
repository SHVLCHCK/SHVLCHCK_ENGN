// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>One battle: its map, who stands where, who comes later, and what it is about.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>battle.json</c>. The format is <c>schemas/battle.schema.json</c>. Who the fighters are is
/// in a <see cref="FightersFile"/>, so that several battles can share them.
/// </remarks>
public sealed record BattleFile
{
    /// <summary>Gets what the battle is about.</summary>
    [DataValue("What the battle is about, as the heroes see it.")]
    public required BattleAim Aim { get; init; }

    /// <summary>Gets what each character of <see cref="Rows"/> is.</summary>
    [DataValue(
        "What each character of the drawing in 'rows' is. A name here is one character that a US keyboard has, but not a space, a "
            + "double quote or a backslash.")]
    public required IReadOnlyDictionary<string, BattleTile> Legend { get; init; }

    /// <summary>Gets the map as a drawing made of text, with one text for each row of tiles, from the top to the bottom.</summary>
    [DataValue(
        "The map as a drawing made of text, with one text for each row of tiles, from the top to the bottom. Each character is a "
            + "tile that 'legend' explains. All rows need the same number of characters.")]
    public required IReadOnlyList<string> Rows { get; init; }

    /// <summary>Gets who comes later, or null for nobody.</summary>
    [DataValue("Who comes later, or only on some levels. Leave it out when everybody is there from the beginning.")]
    public IReadOnlyList<BattleArrival>? Arrivals { get; init; }

    internal static DataFormat<BattleFile> Format { get; } = new(
        "battle", version: 1, "One battle: its map, who stands where, who comes later, and what it is about.", BattlesJson.Default.BattleFile);

    /// <summary>Reads the file, and finds everything that cannot work, also together with the fighters.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>battle.json</c>.</param>
    /// <param name="fighters">Who can fight.</param>
    /// <returns>The battle, for the constructor of <see cref="Battle"/>.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static BattleFile Load(GameData data, string fileName, FightersFile fighters)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(fighters);
        return data.ReadChecked(() =>
        {
            BattleFile file = data.Read(fileName, Format);
            BattleMistakes.ThrowIfAny(fileName, BattleFileCheck.FindMistakes(file, fighters, data.ReadBytes(fileName)));
            return file;
        });
    }
}

/// <summary>What a battle is about, for data files.</summary>
/// <remarks>
/// Whatever it is about, the heroes win when nobody of the others is left, and lose when nobody of theirs is. Whoever has not arrived yet
/// counts as somebody.
/// </remarks>
public sealed record BattleAim
{
    /// <summary>Gets what the heroes have to do.</summary>
    [DataValue(
        "What the heroes have to do. 'driveOff' beats everybody until the last round is over. 'holdOut' only has to last that long. 'keepSafe' "
            + "is the same, but the battle is lost as soon as 'fighter' is out.")]
    public required AimKind Kind { get; init; }

    /// <summary>Gets the last round.</summary>
    [DataValue("The last round. Both sides have one turn in each round. When it is over, the battle ends.", Minimum = 1, Maximum = 999)]
    public required int LastRound { get; init; }

    /// <summary>Gets the name of the kind of fighter that has to be kept safe, or null.</summary>
    [DataValue("Who has to be kept safe, with a name from the fighters. Only for 'keepSafe', which needs it.")]
    public string? Fighter { get; init; }
}

/// <summary>What the heroes have to do in a battle, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<AimKind>))]
public enum AimKind
{
    /// <summary>Beat everybody before the last round is over.</summary>
    DriveOff,

    /// <summary>Still have somebody when the last round is over.</summary>
    HoldOut,

    /// <summary>The same as <see cref="HoldOut"/>, but one fighter must not go out.</summary>
    KeepSafe,
}

/// <summary>What one character in the drawing of a battle is, for data files.</summary>
public sealed record BattleTile
{
    /// <summary>Gets how many steps it takes to enter the tile, or null for one.</summary>
    [DataValue("How many steps it takes to enter the tile. Leave it out for 1.", Minimum = 1, Maximum = 100)]
    public int? Steps { get; init; }

    /// <summary>Gets whether nobody can enter the tile.</summary>
    [DataValue("Put true when nobody can enter the tile, such as a wall or water.")]
    public bool? IsClosed { get; init; }

    /// <summary>Gets whether nothing can be thrown over the tile.</summary>
    [DataValue("Put true when nothing can be thrown over the tile, such as a wall. Water is only closed.")]
    public bool? StopsThrows { get; init; }

    /// <summary>Gets the name of the kind of fighter that begins here, or null for nobody.</summary>
    [DataValue("Who begins here, with a name from the fighters. Somebody large stands here with the lower left tile.")]
    public string? Fighter { get; init; }

    /// <summary>Gets the side of the fighter, or null for the heroes.</summary>
    [DataValue("The side of 'fighter'. Leave it out for the heroes.")]
    public BattleSide? Side { get; init; }

    /// <summary>Gets a name for the tile, or null.</summary>
    [DataValue(
        "A name for the tile, for 'arrivals' and for the game. Several tiles can have the same one.",
        Pattern = FightersCheck.NamePattern,
        PatternMeaning = FightersCheck.NamePatternMeaning)]
    public string? Mark { get; init; }
}

/// <summary>Somebody who comes later into a battle, for data files.</summary>
public sealed record BattleArrival
{
    /// <summary>Gets the round in which they come.</summary>
    [DataValue("The round at whose beginning they come. 1 is there from the beginning.", Minimum = 1, Maximum = 999)]
    public required int Round { get; init; }

    /// <summary>Gets the mark of the map where they come.</summary>
    [DataValue(
        "The mark in the drawing where they come. When several tiles have it, they take the first free one. When none is free, they wait for "
            + "the next round.")]
    public required string Mark { get; init; }

    /// <summary>Gets the name of the kind of fighter.</summary>
    [DataValue("Who comes, with a name from the fighters.")]
    public required string Fighter { get; init; }

    /// <summary>Gets their side, or null for the enemies.</summary>
    [DataValue("Their side. Leave it out for the enemies.")]
    public BattleSide? Side { get; init; }

    /// <summary>Gets the levels on which they come, or null for all.</summary>
    [DataValue("The levels on which they come. Leave it out for all levels.")]
    public IReadOnlyList<BattleLevel>? Levels { get; init; }
}
