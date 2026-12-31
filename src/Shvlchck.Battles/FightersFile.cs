// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>Everybody who can fight in the battles of a game: how much they can take, how far they go, and what they can do.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>fighters.json</c>, and serves every battle of the game. The format is
/// <c>schemas/fighters.schema.json</c>. Where they stand and what a battle is about is in a <see cref="BattleFile"/>. What only the game knows,
/// such as pictures, sounds and names to show, belongs into a file of the game, under the same names.
/// </remarks>
public sealed record FightersFile
{
    /// <summary>Gets the kinds of fighters by their names.</summary>
    [DataValue("The kinds of fighters, by names of your own, such as 'rat'. A name has only lowercase letters, digits and hyphens.")]
    public required IReadOnlyDictionary<string, BattleFighterKind> Fighters { get; init; }

    /// <summary>Gets what fighters can do by its names.</summary>
    [DataValue("What fighters can do, by names of your own, such as 'bite'. Several kinds of fighters can share an action.")]
    public required IReadOnlyDictionary<string, BattleAction> Actions { get; init; }

    /// <summary>Gets the conditions by their names, or null for none.</summary>
    [DataValue("What can last for some turns, by names of your own, such as 'dazed'. Leave it out when there is nothing like that.")]
    public IReadOnlyDictionary<string, BattleCondition>? Conditions { get; init; }

    /// <summary>Gets how the computer plays, or null for the usual way.</summary>
    [DataValue("How the computer plays. Leave it out for the usual way, which is good enough to begin with.")]
    public OpponentSettings? Opponent { get; init; }

    internal static DataFormat<FightersFile> Format { get; } = new(
        "fighters", version: 1, "Everybody who can fight in the battles of the game.", BattlesJson.Default.FightersFile);

    /// <summary>Reads the file, and finds everything that cannot work.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>fighters.json</c>.</param>
    /// <returns>The fighters.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static FightersFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            FightersFile file = data.Read(fileName, Format);
            BattleMistakes.ThrowIfAny(fileName, FightersCheck.FindMistakes(file, data.ReadBytes(fileName)));
            return file;
        });
    }

    /// <summary>Gives the settings of a kind of fighter.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such fighter. The message lists those that there are.</exception>
    public BattleFighterKind GetFighter(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Fighters.GetValueOrDefault(name)
            ?? throw new ArgumentException($"There is no fighter '{name}'. The fighters are {BattleMistakes.ListNames(Fighters.Keys)}.", nameof(name));
    }

    /// <summary>Gives the settings of an action.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such action. The message lists those that there are.</exception>
    public BattleAction GetAction(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Actions.GetValueOrDefault(name)
            ?? throw new ArgumentException($"There is no action '{name}'. The actions are {BattleMistakes.ListNames(Actions.Keys)}.", nameof(name));
    }
}

/// <summary>One kind of fighter, for data files.</summary>
public sealed record BattleFighterKind
{
    /// <summary>Gets how much they can take.</summary>
    [DataValue("How much they can take. Whoever has none left is out. Small numbers such as 3 to 8 are easy to count for the player.", Minimum = 1, Maximum = 9999)]
    public required int Health { get; init; }

    /// <summary>Gets how far they go in a turn.</summary>
    [DataValue("How many steps they can go in a turn before they do something. 0 always stays where it is.", Minimum = 0, Maximum = 100)]
    public required int Steps { get; init; }

    /// <summary>Gets how far they go in a turn in which they do nothing else, or null for as far as otherwise.</summary>
    [DataValue(
        "How many steps they can go when they do nothing else in that turn. Leave it out when running is not faster.", Minimum = 1, Maximum = 100)]
    public int? RunSteps { get; init; }

    /// <summary>Gets how many tiles they are wide and high, or null for one.</summary>
    [DataValue("How many tiles they are wide and high. 2 stands on two by two tiles. Leave it out for one tile.", Minimum = 1, Maximum = 5)]
    public int? Size { get; init; }

    /// <summary>Gets the names of what they can do.</summary>
    [DataValue("What they can do, with names from 'actions'. Whoever has nothing here can only go.")]
    public required IReadOnlyList<string> Actions { get; init; }

    /// <summary>Gets how important they are to the computer, in percent, or null for as much as everybody.</summary>
    [DataValue(
        "How important they are to the computer, on both sides, in percent. 200 is worth two of the others. Leave it out for 100.",
        Minimum = 0,
        Maximum = 1000)]
    public int? ImportancePercent { get; init; }

    internal int SizeOrOne => Size ?? 1;
}
