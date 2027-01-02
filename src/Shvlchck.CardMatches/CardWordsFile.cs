// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>The words from which <see cref="CardWords"/> writes the text of each card.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>card-words.json</c>. The format is <c>schemas/card-words.schema.json</c>. Names in braces
/// become something else, such as <c>{amount}</c>. One that begins with a big letter, such as <c>{Effects}</c>, lets what comes there begin with one.
/// </remarks>
public sealed record CardWordsFile
{
    /// <summary>Gets how parts are put together.</summary>
    [DataValue("How parts are put together. The first letter of each ability becomes a big one by itself, so write the words with small ones.")]
    public required JoinWords Joins { get; init; }

    /// <summary>Gets what each keyword means, by the names of the game, or null.</summary>
    [DataValue(
        "What each keyword means, with its name from 'keywords' in the rules, such as for a note beside the card. Leave it out, or explain all of them.")]
    public IReadOnlyDictionary<string, string>? Keywords { get; init; }

    /// <summary>Gets the line of cards with <see cref="CardEntry.LocksShards"/>, or null.</summary>
    [DataValue("The line of a card with 'locksShards', such as 'locks {amount} shards'.")]
    public CountedText? LocksShards { get; init; }

    /// <summary>Gets the words for the moments, or null.</summary>
    [DataValue(
        "The words for the moments at which abilities begin. A card that is used up when it is played says only what it does, and needs none.")]
    public IReadOnlyList<MomentWords>? Moments { get; init; }

    /// <summary>Gets the words for abilities that a player uses, or null.</summary>
    [DataValue("The words for abilities that a player uses, and for what they cost.")]
    public PriceWords? Price { get; init; }

    /// <summary>Gets the words for whose turn it has to be, or null.</summary>
    [DataValue("The words for 'isOwnTurn' in a condition.")]
    public TurnWords? Turns { get; init; }

    /// <summary>Gets the words for what is counted, or null.</summary>
    [DataValue("The words for what is counted, in conditions and in amounts.")]
    public IReadOnlyList<CountWords>? Counts { get; init; }

    /// <summary>Gets the words for the effects, or null.</summary>
    [DataValue("The words for what abilities do.")]
    public EffectWords? Effects { get; init; }

    /// <summary>Gets the words for the targets, or null.</summary>
    [DataValue("The words for those to whom something happens. 'chosenEnemyOfKind' is not here, because its words are in 'kinds'.")]
    public IReadOnlyList<TargetWords>? Targets { get; init; }

    /// <summary>Gets the words for kinds of cards, or null.</summary>
    [DataValue("The words for cards of certain kinds, one for each list of kinds that an effect names.")]
    public IReadOnlyList<KindWords>? Kinds { get; init; }

    /// <summary>Gets what is said about cards beside their kind, or null.</summary>
    [DataValue("What is said about cards beside their kind, for effects that look for one.")]
    public LimitWords? Limits { get; init; }

    /// <summary>Gets the words for tokens, or null.</summary>
    [DataValue("The words for tokens, by their names in the card files. 'one' has an article, such as 'an Old Owl', and 'many' has none, such as 'Old Owls'.")]
    public IReadOnlyDictionary<string, CountedText>? Tokens { get; init; }

    internal static DataFormat<CardWordsFile> Format { get; } = new(
        "card-words", version: 1, "The words from which the engine writes the text of each card.", CardMatchesJson.Default.CardWordsFile);
}

/// <summary>A text for one and another one for many, for data files.</summary>
public sealed record CountedText
{
    /// <summary>Gets the text for one.</summary>
    [DataValue("The text for an amount of 1. When nothing is counted, it is the text for one target. It does not need to have the amount when there is 'many'.")]
    public required string One { get; init; }

    /// <summary>Gets the text for all other amounts, or null when it is the same.</summary>
    [DataValue("The text for all other amounts, or for many targets. Left out, it is the same as 'one'.")]
    public string? Many { get; init; }
}

/// <summary>How parts of a text are put together, for data files.</summary>
public sealed record JoinWords
{
    /// <summary>Gets how things in a list are put together.</summary>
    [DataValue("Two things in a list, such as keywords and the parts of a price: '{first}, {second}'.")]
    public required string List { get; init; }

    /// <summary>Gets how two effects are put together that come one after the other.</summary>
    [DataValue("Two effects that come one after the other: '{first}, then {second}'.")]
    public required string Then { get; init; }

    /// <summary>Gets how two effects are put together that hold at the same time.</summary>
    [DataValue("Two effects that always hold: '{first} and {second}'.")]
    public required string And { get; init; }

    /// <summary>Gets how an ability ends.</summary>
    [DataValue("A whole ability: '{text}.'.")]
    public required string Sentence { get; init; }
}

/// <summary>The words for a moment, for data files.</summary>
public sealed record MomentWords
{
    /// <summary>Gets the moment.</summary>
    [DataValue("The moment.")]
    public required AbilityMoment When { get; init; }

    /// <summary>Gets the text.</summary>
    [DataValue("The whole ability, such as 'when this dies, {effects}'.")]
    public required string Text { get; init; }
}

/// <summary>The words for an ability that a player uses, for data files.</summary>
public sealed record PriceWords
{
    /// <summary>Gets the whole ability.</summary>
    [DataValue("The whole ability, such as '{price}: {Effects}'.")]
    public required string Text { get; init; }

    /// <summary>Gets the words for shards, or null.</summary>
    [DataValue("What it costs in shards, such as 'pay {amount}'.")]
    public CountedText? Shards { get; init; }

    /// <summary>Gets the words for exhausting the card, or null.</summary>
    [DataValue("That the card is exhausted for it, such as 'exhaust'.")]
    public string? Exhausts { get; init; }

    /// <summary>Gets the words for an ability that works once in a turn, or null.</summary>
    [DataValue("That it can be used once in each turn, such as 'once per turn'. It comes first.")]
    public string? OncePerTurn { get; init; }
}

/// <summary>The words for whose turn it has to be, for data files.</summary>
public sealed record TurnWords
{
    /// <summary>Gets the words for a turn of the own player, or null.</summary>
    [DataValue("For a turn of the player of the card, such as 'during your turn, {effects}'.")]
    public string? Own { get; init; }

    /// <summary>Gets the words for a turn of the other player, or null.</summary>
    [DataValue("For a turn of the other player, such as 'during the enemy's turn, {effects}'.")]
    public string? Other { get; init; }
}

/// <summary>The words for something that is counted, for data files.</summary>
public sealed record CountWords
{
    /// <summary>Gets what is counted.</summary>
    [DataValue("What is counted.")]
    public required AbilityCount Count { get; init; }

    /// <summary>Gets the words for a condition with <see cref="AbilityCondition.AtLeast"/>, or null.</summary>
    [DataValue("For 'atLeast', such as 'if you control {amount} or more creatures, {effects}'.")]
    public CountedText? AtLeast { get; init; }

    /// <summary>Gets the words for a condition with <see cref="AbilityCondition.AtMost"/>, or null.</summary>
    [DataValue("For 'atMost', such as 'if you control {amount} or fewer creatures, {effects}'.")]
    public CountedText? AtMost { get; init; }

    /// <summary>Gets the words for a condition with both, or null.</summary>
    [DataValue("For both together, such as 'if you control {least} to {most} creatures, {effects}'.")]
    public string? Between { get; init; }

    /// <summary>Gets the words for an effect with <c>forEach</c>, or null.</summary>
    [DataValue("For 'forEach', such as '{effect} for each creature you control'.")]
    public string? ForEach { get; init; }
}

/// <summary>The words for a target, for data files.</summary>
public sealed record TargetWords
{
    /// <summary>Gets the target.</summary>
    [DataValue("The target.")]
    public required EffectTarget Target { get; init; }

    /// <summary>Gets the text.</summary>
    [DataValue("How it is called, such as 'an enemy creature'.")]
    public required string Text { get; init; }

    /// <summary>Gets whether it is called like many.</summary>
    [DataValue("Put true when the text means many, such as 'your creatures'. Effects then use their text for 'many'.")]
    public bool? IsMany { get; init; }

    /// <summary>Gets how it is called when the same ability named it before, or null.</summary>
    [DataValue("How a chosen target is called when the same ability named it before, such as 'that creature'. Only for targets that begin with 'chosen'.")]
    public string? Again { get; init; }
}

/// <summary>The words for cards of certain kinds, for data files.</summary>
public sealed record KindWords
{
    /// <summary>Gets the names of the kinds, or null for all.</summary>
    [DataValue("The kinds, with names from 'kinds' in the rules, as an effect lists them. The order does not matter. Left out, it means all cards.")]
    public IReadOnlyList<string>? Kinds { get; init; }

    /// <summary>Gets the words for one, or null.</summary>
    [DataValue("One of them, for effects that look for a card, such as 'a spell'.")]
    public string? One { get; init; }

    /// <summary>Gets the words for many, or null.</summary>
    [DataValue("Many of them, for costs that change, such as 'spells'.")]
    public string? Many { get; init; }

    /// <summary>Gets the words for <see cref="CardTarget.ChosenEnemyOfKind"/>, or null.</summary>
    [DataValue("One of the other side, for the target 'chosenEnemyOfKind', such as 'an enemy relic'.")]
    public string? OneEnemy { get; init; }

    /// <summary>Gets how that target is called when the same ability named it before, or null.</summary>
    [DataValue("How that target is called when the same ability named it before, such as 'that relic'.")]
    public string? EnemyAgain { get; init; }
}

/// <summary>What is said about cards beside their kind, for data files.</summary>
public sealed record LimitWords
{
    /// <summary>Gets the words for what a card can cost at most, or null.</summary>
    [DataValue("For 'mostCost', such as '{cards} costing {cost} or less'.")]
    public string? MostCost { get; init; }

    /// <summary>Gets the words for a card of the same group, or null.</summary>
    [DataValue("For 'sameGroup', such as '{cards} of the same faction'.")]
    public string? SameGroup { get; init; }
}
