// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>The rules of a card game for two: how a match begins and ends, what a turn is, what cards cost, and which kinds of cards there are.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>card-rules.json</c>. The format is <c>schemas/card-rules.schema.json</c>. The cards
/// themselves are in a <see cref="CardSetFile"/>.
/// </remarks>
public sealed record CardRulesFile
{
    /// <summary>Gets the life of each player when a match begins.</summary>
    [DataValue("The life of each player when a match begins. Whoever has none left loses.", Minimum = 1, Maximum = 9999)]
    public required int Life { get; init; }

    /// <summary>Gets what a deck has to be like.</summary>
    [DataValue("What a deck has to be like.")]
    public required DeckRules Deck { get; init; }

    /// <summary>Gets how many cards a hand has.</summary>
    [DataValue("How many cards a hand has, at the beginning and later.")]
    public required HandRules Hand { get; init; }

    /// <summary>Gets what happens in each turn.</summary>
    [DataValue("What happens in each turn, and how long a match can be.")]
    public required TurnRules Turns { get; init; }

    /// <summary>Gets how cards are paid for, or null when they cost nothing.</summary>
    [DataValue("Cards are paid for with shards, which are cards that a player puts down for that. Leave it out when cards cost nothing.")]
    public ShardRules? Shards { get; init; }

    /// <summary>Gets the kinds of cards by their names.</summary>
    [DataValue(
        "The kinds of cards, by names of your own, such as 'creature'. A name has only lowercase letters, digits and hyphens. The ones that "
            + "stay on the table lie there in this order.")]
    public required IReadOnlyDictionary<string, CardKindRules> Kinds { get; init; }

    /// <summary>Gets the keywords that the game has, by the names that the game gives them, or null for none.</summary>
    [DataValue(
        "The keywords that the game has, by names of your own, such as \"Swift\": \"attacksAtOnce\". Cards use your names. Leave out what the "
            + "game does not have.")]
    public IReadOnlyDictionary<string, CardKeyword>? Keywords { get; init; }

    /// <summary>Gets what cards are worth when the match chooses a target, or null for the usual.</summary>
    [DataValue(
        "What a card is worth when the match itself chooses a target, for abilities that begin by themselves. It hurts the card of the other side "
            + "that is worth the most, and helps the best own one. Leave it out for the usual numbers.")]
    public CardWorthRules? Worth { get; init; }

    /// <summary>Gets how many tokens and copies can be on the table at once, or null for none.</summary>
    [DataValue(
        "How many tokens and copies can be on the table at once, for both sides together. When no more fit, a new one does not come. Leave it "
            + "out when the game has none.",
        Minimum = 0,
        Maximum = 200)]
    public int? MostTokens { get; init; }

    internal static DataFormat<CardRulesFile> Format { get; } = new(
        "card-rules", version: 1, "The rules of a card game for two: turns, costs, and the kinds of cards.", CardMatchesJson.Default.CardRulesFile);

    /// <summary>Reads the file, and finds everything that cannot work.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>card-rules.json</c>.</param>
    /// <returns>The rules, for <see cref="CardCatalog.Load"/>.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static CardRulesFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            CardRulesFile file = data.Read(fileName, Format);
            CardMistakes.ThrowIfAny(fileName, data.ReadBytes(fileName), CardRulesCheck.FindMistakes(file));
            return file;
        });
    }

    /// <summary>Finds the name that the game gives a keyword, to show it to players.</summary>
    /// <param name="keyword">The keyword.</param>
    /// <returns>The name, or null when the game does not have this keyword.</returns>
    public string? FindName(CardKeyword keyword)
    {
        foreach ((string name, CardKeyword named) in Keywords ?? new Dictionary<string, CardKeyword>())
        {
            if (named == keyword)
            {
                return name;
            }
        }

        return null;
    }
}

/// <summary>What a deck has to be like, for data files.</summary>
public sealed record DeckRules
{
    /// <summary>Gets how many cards a deck has.</summary>
    [DataValue("How many cards a deck has.", Minimum = 1, Maximum = 400)]
    public required int Cards { get; init; }

    /// <summary>Gets how often the same card can be in a deck.</summary>
    [DataValue("How often the same card can be in a deck.", Minimum = 1, Maximum = 400)]
    public required int MostCopies { get; init; }

    /// <summary>Gets what happens to somebody who has to draw a card and has none left.</summary>
    [DataValue("What happens to a player who has to draw a card from an empty deck. 'loses' ends the match at once. 'drawsNothing' goes on.")]
    public required EmptyDeck WhenEmpty { get; init; }
}

/// <summary>What happens to somebody who has to draw a card from an empty deck, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<EmptyDeck>))]
public enum EmptyDeck
{
    /// <summary>They lose the match at once.</summary>
    Loses,

    /// <summary>They get no card, and the match goes on.</summary>
    DrawsNothing,
}

/// <summary>How many cards a hand has, for data files.</summary>
public sealed record HandRules
{
    /// <summary>Gets how many cards each player has when a match begins.</summary>
    [DataValue("How many cards each player draws before the first turn.", Minimum = 0, Maximum = 100)]
    public required int AtStart { get; init; }

    /// <summary>Gets how often a player can put the first hand back and draw another one, or null for never.</summary>
    [DataValue("How often a player can put the first hand back into the deck and draw another one. Leave it out for never.", Minimum = 0, Maximum = 10)]
    public int? TimesPutBack { get; init; }

    /// <summary>Gets how many cards such another hand has, or null for as many as the first one.</summary>
    [DataValue("How many cards that other hand has. Leave it out for as many as 'atStart'.", Minimum = 0, Maximum = 100)]
    public int? AfterPuttingBack { get; init; }

    /// <summary>Gets how many cards fit into a hand, or null for any number.</summary>
    [DataValue("How many cards fit into a hand. A card that is drawn beyond that is put away. Leave it out for no limit.", Minimum = 1, Maximum = 400)]
    public int? Most { get; init; }
}

/// <summary>What happens in each turn, for data files.</summary>
public sealed record TurnRules
{
    /// <summary>Gets how many cards a player draws when their turn begins.</summary>
    [DataValue("How many cards a player draws when their turn begins.", Minimum = 0, Maximum = 100)]
    public required int CardsDrawn { get; init; }

    /// <summary>Gets whether the player who begins draws in the first turn too.</summary>
    [DataValue("Whether the player who begins draws in the first turn too.")]
    public required bool FirstPlayerDraws { get; init; }

    /// <summary>Gets how many cards a player can play in a turn of their own, or null for any number.</summary>
    [DataValue("How many cards a player can play in a turn of their own. Leave it out for any number.", Minimum = 1, Maximum = 100)]
    public int? MostCardsPlayed { get; init; }

    /// <summary>Gets whether damage goes away when a turn ends.</summary>
    [DataValue("Whether all damage on cards goes away when a turn ends. Otherwise it stays until the card is healed.")]
    public required bool HealsAtEnd { get; init; }

    /// <summary>Gets the number of the last turn, or null when a match can go on forever.</summary>
    [DataValue(
        "The number of the last turn, where the turns of both players count. After it, whoever has more life wins, and the same life is a draw. "
            + "Leave it out for no limit.",
        Minimum = 1,
        Maximum = 9999)]
    public int? LastTurn { get; init; }
}

/// <summary>How cards are paid for with other cards, for data files.</summary>
/// <remarks>
/// A player puts a card from the hand down as a shard, where only they see which one it is. Everybody sees its group. Each shard pays for 1 in
/// each turn.
/// </remarks>
public sealed record ShardRules
{
    /// <summary>Gets how many cards a player can put down as shards in a turn.</summary>
    [DataValue("How many cards a player can put down as shards in a turn.", Minimum = 1, Maximum = 100)]
    public required int InEachTurn { get; init; }

    /// <summary>Gets how many shards a player can have.</summary>
    [DataValue("How many shards a player can have.", Minimum = 1, Maximum = 400)]
    public required int Most { get; init; }

    /// <summary>Gets for how much of its cost a card needs a shard of its own group, or null when the group does not matter.</summary>
    [DataValue(
        "A card needs one shard of its own group for each of these in its cost, rounded up. With 3, a card that costs 4 needs 2 of them. Spent "
            + "shards count too, and a card without a group needs none. Leave it out when the group does not matter.",
        Minimum = 1,
        Maximum = 100)]
    public int? CostForEachOfGroup { get; init; }
}

/// <summary>One kind of card, for data files.</summary>
public sealed record CardKindRules
{
    /// <summary>Gets whether a card of this kind stays on the table.</summary>
    [DataValue("Whether a card of this kind stays on the table. Otherwise it is used up when it is played.")]
    public required bool StaysOnTable { get; init; }

    /// <summary>Gets whether it fights.</summary>
    [DataValue("Put true when cards of this kind attack and block. They need 'attack' and 'health'. Only for kinds that stay on the table.")]
    public bool? Fights { get; init; }

    /// <summary>Gets whether it is played while the other side attacks.</summary>
    [DataValue("Put true when cards of this kind are played only by the side that is attacked, before it chooses who blocks.")]
    public bool? IsReaction { get; init; }

    /// <summary>Gets the name of another kind that it also is, or null.</summary>
    [DataValue(
        "The name of another kind that it also is, such as 'creature' for a champion. It then lies among those cards, and counts for their 'most' "
            + "too.")]
    public string? CountsAs { get; init; }

    /// <summary>Gets how many one side can have on the table, or null for any number.</summary>
    [DataValue("How many of them one side can have on the table. Leave it out for any number.", Minimum = 1, Maximum = 400)]
    public int? Most { get; init; }

    /// <summary>Gets what happens when one more comes, or null for refusing it.</summary>
    [DataValue(
        "What happens when one more than 'most' comes. 'isRefused' does not let it be played. 'oldestLeaves' makes room: the oldest one goes away. "
            + "Leave it out for 'isRefused'.")]
    public FullRow? WhenFull { get; init; }

    /// <summary>Gets whether no copy can be made of it.</summary>
    [DataValue(
        "Put true when no ability can copy cards of this kind, such as a champion of which there is only one. They are no target for a copy then. "
            + "Only for kinds that stay on the table.")]
    public bool? CannotBeCopied { get; init; }

    internal bool DoesOldestLeave => WhenFull == FullRow.OldestLeaves;
}

/// <summary>What happens when one card more comes than can be on the table, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<FullRow>))]
public enum FullRow
{
    /// <summary>It cannot be played.</summary>
    IsRefused,

    /// <summary>The oldest one goes away.</summary>
    OldestLeaves,
}

/// <summary>What a card is worth when the match itself chooses a target, for data files.</summary>
/// <remarks>Only how the numbers compare to each other matters. A card is worth the sum of everything that is true of it.</remarks>
public sealed record CardWorthRules
{
    private const double UsualForNumbers = 1;
    private const double UsualForAbility = 1.5;
    private const double UsualForOtherCard = 4;

    /// <summary>Gets what each point of attack is worth.</summary>
    [DataValue("What each point of attack is worth. Left out, it is 1.", Minimum = 0, Maximum = 1000)]
    public double? ForAttack { get; init; }

    /// <summary>Gets what each point of health is worth.</summary>
    [DataValue("What each point of health is worth. Left out, it is 1.", Minimum = 0, Maximum = 1000)]
    public double? ForHealth { get; init; }

    /// <summary>Gets what each ability is worth, whatever it does.</summary>
    [DataValue("What each ability is worth, whatever it does. Left out, it is 1.5.", Minimum = 0, Maximum = 1000)]
    public double? ForAbility { get; init; }

    /// <summary>Gets what a card that does not fight is worth, beside what it costs.</summary>
    [DataValue("What a card that does not fight is worth, together with what it costs. Left out, it is 4.", Minimum = 0, Maximum = 1000)]
    public double? ForOtherCard { get; init; }

    /// <summary>Gets what each keyword is worth, by the names of the game, or null.</summary>
    [DataValue("What each keyword is worth, with its name from 'keywords'. One that is left out is worth nothing.", Minimum = 0, Maximum = 1000)]
    public IReadOnlyDictionary<string, double>? Keywords { get; init; }

    /// <summary>Gets what a card that fights is worth more because of its kind, or null.</summary>
    [DataValue("What a card that fights is worth more because of its kind, with names from 'kinds'.", Minimum = 0, Maximum = 1000)]
    public IReadOnlyDictionary<string, double>? Kinds { get; init; }

    internal double Attack => ForAttack ?? UsualForNumbers;

    internal double Health => ForHealth ?? UsualForNumbers;

    internal double Ability => ForAbility ?? UsualForAbility;

    internal double OtherCard => ForOtherCard ?? UsualForOtherCard;
}
