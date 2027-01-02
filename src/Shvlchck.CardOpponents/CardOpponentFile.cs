// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardOpponents;

/// <summary>What a <see cref="CardOpponent"/> likes: when it keeps a hand, which cards it gives up, and what a play has to be worth.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>card-opponent.json</c>. The format is <c>schemas/card-opponent.schema.json</c>. Everything
/// can be left out, and has a usual value then. What a card on the table is worth is not here, but in <see cref="CardRulesFile.Worth"/>, because
/// the match itself needs it too.
/// </remarks>
public sealed record CardOpponentFile
{
    /// <summary>Gets when it keeps its first hand, or null for the usual.</summary>
    [DataValue("When it keeps its first hand. Otherwise it puts the hand back, as often as the rules allow.")]
    public FirstHandNumbers? FirstHand { get; init; }

    /// <summary>Gets when it puts down a shard, and which card, or null for the usual.</summary>
    [DataValue("When it puts a card down as a shard, and which one. Only for games with shards.")]
    public ShardNumbers? Shards { get; init; }

    /// <summary>Gets what it plays in its turn, or null for the usual.</summary>
    [DataValue(
        "What it plays in its turn. It gives points to every card that it could play and every ability that it could use, and takes the best one "
            + "until none is good enough. One point is about what one point of attack on the table is worth.")]
    public PlayNumbers? Plays { get; init; }

    /// <summary>Gets what the effects of cards are worth, or null for the usual.</summary>
    [DataValue("What the effects of cards are worth to it, in the same points. Most have the name that they have in the card files.")]
    public EffectNumbers? Effects { get; init; }

    /// <summary>Gets when it attacks and blocks, or null for the usual.</summary>
    [DataValue("When it attacks and blocks. Only for games with a kind that fights.")]
    public FightNumbers? Fights { get; init; }

    /// <summary>Gets when it plays reactions, or null for the usual.</summary>
    [DataValue("When it plays a reaction to an attack. Only for games with a kind that is a reaction.")]
    public ReactionNumbers? Reactions { get; init; }

    internal static DataFormat<CardOpponentFile> Format { get; } = new(
        "card-opponent", version: 1, "What a computer player of a card game likes.", CardOpponentsJson.Default.CardOpponentFile);

    /// <summary>Reads the file, and finds everything that cannot work.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="catalog">The cards and the rules.</param>
    /// <param name="fileName">The file, such as <c>card-opponent.json</c>.</param>
    /// <returns>The numbers, for a <see cref="CardOpponent"/>.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static CardOpponentFile Load(GameData data, CardCatalog catalog, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(catalog);
        return data.ReadChecked(() =>
        {
            CardOpponentFile file = data.Read(fileName, Format);
            CardOpponentCheck.ThrowIfWrong(file, catalog.Rules, fileName, data.ReadBytes(fileName));
            return file;
        });
    }
}

/// <summary>When an opponent keeps its first hand, for data files.</summary>
public sealed record FirstHandNumbers
{
    /// <summary>Gets what a cheap card costs at most, or null for the usual.</summary>
    [DataValue("A card is cheap when it costs this much or less. Reactions do not count. Left out, it is 3.", Minimum = 0, Maximum = 400)]
    public int? CheapCost { get; init; }

    /// <summary>Gets how many cheap cards a good hand has at least, or null for the usual.</summary>
    [DataValue("A good hand has at least this many cheap cards. Left out, it is 2.", Minimum = 0, Maximum = 400)]
    public int? LeastCheap { get; init; }

    /// <summary>Gets what an expensive card costs at least, or null for the usual.</summary>
    [DataValue("A card is expensive when it costs this much or more. Left out, it is 5.", Minimum = 0, Maximum = 400)]
    public int? ExpensiveCost { get; init; }

    /// <summary>Gets how many expensive cards a good hand has at most, or null for the usual.</summary>
    [DataValue("A good hand has at most this many expensive cards. Left out, it is 2.", Minimum = 0, Maximum = 400)]
    public int? MostExpensive { get; init; }
}

/// <summary>When an opponent puts a card down as a shard, and which one, for data files.</summary>
public sealed record ShardNumbers
{
    /// <summary>Gets below how many shards it always wants one more, or null for the usual.</summary>
    [DataValue("With fewer shards than this, it always wants one more. Left out, it is 5.", Minimum = 0, Maximum = 400)]
    public int? AlwaysBelow { get; init; }

    /// <summary>Gets below how many shards it mostly wants one more, or null for the usual.</summary>
    [DataValue("With fewer shards than this, it wants one more when its hand has 'mostlyWithCards'. Left out, it is 7.", Minimum = 0, Maximum = 400)]
    public int? MostlyBelow { get; init; }

    /// <summary>Gets how many cards its hand has to have for that, or null for the usual.</summary>
    [DataValue("How many cards the hand has to have at least, below 'mostlyBelow'. Left out, it is 3.", Minimum = 0, Maximum = 400)]
    public int? MostlyWithCards { get; init; }

    /// <summary>Gets how many cards its hand has to have with even more shards, or null for the usual.</summary>
    [DataValue(
        "How many cards the hand has to have at least, from 'mostlyBelow' on. It also wants one more when it cannot pay for any of its cards. Left "
            + "out, it is 7.",
        Minimum = 0,
        Maximum = 400)]
    public int? LaterWithCards { get; init; }

    /// <summary>Gets what makes a card worth keeping in the hand, or null for the usual.</summary>
    [DataValue("What makes a card worth keeping in the hand. The one with the fewest points becomes the shard.")]
    public ShardCardNumbers? Cards { get; init; }
}

/// <summary>What makes a card worth keeping in the hand, for data files.</summary>
public sealed record ShardCardNumbers
{
    /// <summary>Gets what each shard of its cost is worth, or null for the usual.</summary>
    [DataValue("The points for each shard that a card costs, up to 'mostCost'. Left out, it is 0.5.", Minimum = -1000, Maximum = 1000)]
    public double? ForCost { get; init; }

    /// <summary>Gets up to which cost that counts, or null for the usual.</summary>
    [DataValue("The cost up to which 'forCost' counts. Left out, it is 6.", Minimum = 0, Maximum = 400)]
    public int? MostCost { get; init; }

    /// <summary>Gets the points of a card that it could play soon, or null for the usual.</summary>
    [DataValue("The points of a card that it could just pay for with one more shard. Left out, it is 2.5.", Minimum = -1000, Maximum = 1000)]
    public double? ForSoon { get; init; }

    /// <summary>Gets how many points a card loses that is much too expensive for now, or null for the usual.</summary>
    [DataValue("How many points a card loses that is much too expensive for a long time. Left out, it is 3.", Minimum = -1000, Maximum = 1000)]
    public double? ForLate { get; init; }

    /// <summary>Gets the points of a card without a group, or null for the usual.</summary>
    [DataValue(
        "The points of a card without a group, because as a shard it helps to play no other card. Only for games with 'costForEachOfGroup' in the "
            + "rules. Left out, it is 1.5.",
        Minimum = -1000,
        Maximum = 1000)]
    public double? ForNoGroup { get; init; }

    /// <summary>Gets how many points a card loses when more shards of its group are needed, or null for the usual.</summary>
    [DataValue(
        "How many points a card loses while there are too few shards of its group to play it. Only for games with 'costForEachOfGroup' in the "
            + "rules. Left out, it is 2.5.",
        Minimum = -1000,
        Maximum = 1000)]
    public double? ForNeededGroup { get; init; }

    /// <summary>Gets the points for each kind, or null for none.</summary>
    [DataValue("More points for a card of a kind, with names from 'kinds' in the rules. Below 0, it goes sooner.", Minimum = -1000, Maximum = 1000)]
    public IReadOnlyDictionary<string, double>? Kinds { get; init; }

    /// <summary>Gets the points for each label that the game gives its cards, or null for none.</summary>
    [DataValue(
        "More points for a card with a label, such as \"rare\": 3. The labels are names of the game, which says in its code which card has which "
            + "one.",
        Minimum = -1000,
        Maximum = 1000)]
    public IReadOnlyDictionary<string, double>? Labels { get; init; }
}

/// <summary>What an opponent plays in its turn, for data files.</summary>
public sealed record PlayNumbers
{
    /// <summary>Gets what a play has to be worth, or null for the usual.</summary>
    [DataValue("A play is good enough with more points than this. A higher number makes it save its cards. Left out, it is 3.", Minimum = -1000, Maximum = 1000)]
    public double? Above { get; init; }

    /// <summary>Gets how many points an ability loses for each shard that it costs, or null for the usual.</summary>
    [DataValue("How many points the use of an ability loses for each shard that it costs. Left out, it is 0.8.", Minimum = 0, Maximum = 1000)]
    public double? ForShard { get; init; }

    /// <summary>Gets how many points an ability loses that exhausts a card that fights, or null for the usual.</summary>
    [DataValue("How many points the use of an ability loses when it exhausts a card that fights, which cannot attack or block then. Left out, it is 0.5.", Minimum = 0, Maximum = 1000)]
    public double? ForExhausting { get; init; }

    /// <summary>Gets what cards of each kind are worth, or null for the usual.</summary>
    [DataValue(
        "What it is worth to play a card of each kind, with names from 'kinds' in the rules. Reactions are not among them. A kind that is left out "
            + "has the usual numbers.")]
    public IReadOnlyDictionary<string, PlayKindNumbers>? Kinds { get; init; }
}

/// <summary>What it is worth to play a card of one kind, for data files. The points are added up.</summary>
public sealed record PlayKindNumbers
{
    /// <summary>Gets the points that each card of the kind has, or null for the usual.</summary>
    [DataValue("The points that each card of this kind has. Left out, it is 5 for one that fights, 0 for one that is used up, and else 4.2.", Minimum = -1000, Maximum = 1000)]
    public double? Points { get; init; }

    /// <summary>Gets the points for each shard that it costs, or null for the usual.</summary>
    [DataValue("The points for each shard that it costs now. Left out, it is 0.15 for one that fights, 0.25 for one that is used up, and else 0.4.", Minimum = -1000, Maximum = 1000)]
    public double? ForCost { get; init; }

    /// <summary>Gets the points for each point of its attack, or null for the usual.</summary>
    [DataValue("The points for each point of its attack. Left out, it is 0.8.", Minimum = -1000, Maximum = 1000)]
    public double? ForAttack { get; init; }

    /// <summary>Gets the points for each point of its health, or null for the usual.</summary>
    [DataValue("The points for each point of its health. Left out, it is 0.6.", Minimum = -1000, Maximum = 1000)]
    public double? ForHealth { get; init; }

    /// <summary>Gets the points for each of its keywords, or null for the usual.</summary>
    [DataValue("The points for each of its keywords. Left out, it is 0.75.", Minimum = -1000, Maximum = 1000)]
    public double? ForKeyword { get; init; }

    /// <summary>Gets the points for each of its abilities, whatever they do, or null for the usual.</summary>
    [DataValue(
        "The points for each of its abilities, whatever it does. Left out, it is 0.75 for one that fights, 0 for one that is used up, and else 0.8.",
        Minimum = -1000,
        Maximum = 1000)]
    public double? ForAbility { get; init; }

    /// <summary>Gets how much of what it does when it is played counts, or null for the usual.</summary>
    [DataValue(
        "How much of the points for what it does at once counts, by 'effects'. With 1, all of it. Left out, it is 0.6 for one that fights, and "
            + "else 1.",
        Minimum = 0,
        Maximum = 1000)]
    public double? ForPlayed { get; init; }

    /// <summary>Gets how many points it loses when another card leaves the table for it, or null for the usual.</summary>
    [DataValue("How many points it loses when another card has to leave the table for it. Left out, it is 4 for one that fights, and else 5.", Minimum = 0, Maximum = 1000)]
    public double? ForReplacing { get; init; }

    /// <summary>Gets how many points it loses when that card costs as much or more, or null for the same number.</summary>
    [DataValue("How many it loses instead when the one that leaves costs as much or more. Left out, it is the same as 'forReplacing'.", Minimum = 0, Maximum = 1000)]
    public double? ForReplacingBetter { get; init; }
}

/// <summary>What the effects of cards are worth to an opponent, for data files.</summary>
public sealed record EffectNumbers
{
    /// <summary>Gets what each point of damage is worth, or null for the usual.</summary>
    [DataValue(
        "Each point of damage to the other player, and how much of the points of a card counts that is chosen for damage. Damage to itself counts "
            + "against it. Left out, it is 0.9.",
        Minimum = 0,
        Maximum = 1000)]
    public double? Damage { get; init; }

    /// <summary>Gets what each point of damage is worth when chance chooses who takes it, or null for the usual.</summary>
    [DataValue("Each point of damage to a card that chance takes. Left out, it is 0.8.", Minimum = 0, Maximum = 1000)]
    public double? DamageByChance { get; init; }

    /// <summary>Gets what each point of damage to a group is worth that destroys nobody, or null for the usual.</summary>
    [DataValue("Each point of damage to each card of a group that is not destroyed by it. One that is destroyed counts with its worth. Left out, it is 0.3.", Minimum = 0, Maximum = 1000)]
    public double? Hurt { get; init; }

    /// <summary>Gets what each point of life is worth for a player who has little, or null for the usual.</summary>
    [DataValue("Each point of life for a player who has little left. Left out, it is 0.6.", Minimum = 0, Maximum = 1000)]
    public double? Heal { get; init; }

    /// <summary>Gets what each point of attack and health more is worth, or null for the usual.</summary>
    [DataValue("Each point of attack and of health more, when it stays. For one turn, it is about half. Left out, it is 1.", Minimum = 0, Maximum = 1000)]
    public double? Strengthen { get; init; }

    /// <summary>Gets what each point of attack and health less is worth, or null for the usual.</summary>
    [DataValue("Each point of attack and of health less for a card of the other side. Left out, it is 0.7.", Minimum = 0, Maximum = 1000)]
    public double? Weaken { get; init; }

    /// <summary>Gets what a keyword is worth, or null for the usual.</summary>
    [DataValue("A keyword that cards get. Left out, it is 1.2.", Minimum = 0, Maximum = 1000)]
    public double? GiveKeyword { get; init; }

    /// <summary>Gets how much of its worth counts when a card of a group is only held back, or null for the usual.</summary>
    [DataValue(
        "How much of the worth of each card of a group counts when it goes back to the hand, or is exhausted or frozen. Left out, it is 0.35.",
        Minimum = 0,
        Maximum = 1000)]
    public double? HoldBack { get; init; }

    /// <summary>Gets what each point of damage is worth that an attacker does not deal, or null for the usual.</summary>
    [DataValue("Each point of damage that an attacker does not deal, because it leaves the fight. Left out, it is 0.8.", Minimum = 0, Maximum = 1000)]
    public double? LeaveFight { get; init; }

    /// <summary>Gets what each token is worth, or null for the usual.</summary>
    [DataValue("Each token for which there is room. Left out, it is 2.4.", Minimum = 0, Maximum = 1000)]
    public double? MakeTokens { get; init; }

    /// <summary>Gets what each card that it draws is worth, or null for the usual.</summary>
    [DataValue("Each card that it draws, as long as the hand has room. Left out, it is 3.4.", Minimum = 0, Maximum = 1000)]
    public double? Draw { get; init; }

    /// <summary>Gets what each card is worth that the other hand loses, or null for the usual.</summary>
    [DataValue("Each card that the hand of the other player loses. Left out, it is 2.4.", Minimum = 0, Maximum = 1000)]
    public double? Discard { get; init; }

    /// <summary>Gets what each card is worth that the other deck loses, or null for the usual.</summary>
    [DataValue("Each card that the deck of the other player loses. Left out, it is 0.4.", Minimum = 0, Maximum = 1000)]
    public double? PutAwayFromDeck { get; init; }

    /// <summary>Gets what it is worth to find a card in the deck, or null for the usual.</summary>
    [DataValue("A card that it finds in its deck. Left out, it is 4.", Minimum = 0, Maximum = 1000)]
    public double? FindInDeck { get; init; }

    /// <summary>Gets what it is worth to bring a card back into the hand, or null for the usual.</summary>
    [DataValue("A card that comes back from the graveyard into the hand. Left out, it is 3.", Minimum = 0, Maximum = 1000)]
    public double? BringBackToHand { get; init; }

    /// <summary>Gets what it is worth to bring a card back onto the table, or null for the usual.</summary>
    [DataValue("A card that comes back from the graveyard onto the table. An expensive one is worth more. Left out, it is 3.", Minimum = 0, Maximum = 1000)]
    public double? BringBackToTable { get; init; }

    /// <summary>Gets what extra shards are worth, or null for the usual.</summary>
    [DataValue("Extra shards for this turn, when they make another card of the hand possible. Otherwise they are worth nothing. Left out, it is 5.", Minimum = 0, Maximum = 1000)]
    public double? AddExtraShards { get; init; }

    /// <summary>Gets what shards from the deck are worth, or null for the usual.</summary>
    [DataValue("Shards from the deck, until it has nearly as many as it can have. Left out, it is 3.5.", Minimum = 0, Maximum = 1000)]
    public double? AddShardsFromDeck { get; init; }
}

/// <summary>When an opponent attacks and blocks, for data files.</summary>
public sealed record FightNumbers
{
    /// <summary>Gets how much more an attacker may be worth than a blocker when both would be destroyed, or null for the usual.</summary>
    [DataValue(
        "It attacks although both cards would be destroyed, when its own is worth at most this many times as much as the blocker. It risks more "
            + "when the other player has less than half of the life. Left out, it is 1.15.",
        Minimum = 0,
        Maximum = 1000)]
    public double? WorstAttack { get; init; }

    /// <summary>Gets how much the attack of the other side frightens it, or null for the usual.</summary>
    [DataValue(
        "How much of the whole attack on the other side it expects in the next turn. When its life would hardly be enough, it keeps cards back for "
            + "blocking. With 0, it never does. Left out, it is 0.8.",
        Minimum = 0,
        Maximum = 1000)]
    public double? Caution { get; init; }

    /// <summary>Gets how much an attacker has to be worth when both would be destroyed, or null for the usual.</summary>
    [DataValue(
        "It blocks although both cards would be destroyed, when the attacker is worth at least this many times as much as its own. Left out, it "
            + "is 0.9.",
        Minimum = 0,
        Maximum = 1000)]
    public double? WorstBlock { get; init; }
}

/// <summary>When an opponent plays reactions, for data files.</summary>
public sealed record ReactionNumbers
{
    /// <summary>Gets what a reaction has to be worth, or null for the usual.</summary>
    [DataValue("A reaction is good enough with more points than this, by 'effects'. Left out, it is 3.5.", Minimum = -1000, Maximum = 1000)]
    public double? Above { get; init; }

    /// <summary>Gets the points for each shard that it costs, or null for the usual.</summary>
    [DataValue("The points for each shard that it costs. Left out, it is 0.2.", Minimum = -1000, Maximum = 1000)]
    public double? ForCost { get; init; }

    /// <summary>Gets the points that every reaction has more when the attack could end the match, or null for the usual.</summary>
    [DataValue("The points that every reaction has more when the attack could take the whole life. Left out, it is 8.", Minimum = 0, Maximum = 1000)]
    public double? InDanger { get; init; }
}
