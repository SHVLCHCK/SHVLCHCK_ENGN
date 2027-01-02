// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Something that a card can do beyond fighting, put together from building blocks in a data file.</summary>
/// <remarks>
/// There are three kinds: <see cref="MomentAbility"/> begins when something happens, <see cref="UsedAbility"/> when its player wants it, and
/// <see cref="AlwaysAbility"/> holds as long as the card is on the table.
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = KindName)]
[JsonDerivedType(typeof(MomentAbility), "moment")]
[JsonDerivedType(typeof(UsedAbility), "used")]
[JsonDerivedType(typeof(AlwaysAbility), "always")]
public abstract record CardAbility
{
    internal const string KindName = "kind";

    private protected CardAbility()
    {
    }

    /// <summary>Gets what has to be true for it, or null for nothing.</summary>
    [DataValue(
        "What has to be true for it. It is checked when the ability takes place, and not when it begins. An ability that always holds does so only "
            + "while this is true. Leave it out for nothing.")]
    public AbilityCondition? If { get; init; }
}

/// <summary>An ability that begins when something happens, for data files.</summary>
public sealed record MomentAbility : CardAbility
{
    /// <summary>Gets what has to happen.</summary>
    [DataValue(
        "What has to happen. 'played' also counts for a token, a copy and a card that comes back from the graveyard. Cards that are used up when "
            + "they are played can have only this one.")]
    public required AbilityMoment When { get; init; }

    /// <summary>Gets what it does, in this order.</summary>
    [DataValue("What it does, in this order.")]
    public required IReadOnlyList<CardEffect> Effects { get; init; }
}

/// <summary>An ability that the player of the card uses in a turn of their own, for data files.</summary>
public sealed record UsedAbility : CardAbility
{
    /// <summary>Gets how many shards it costs, or null for none.</summary>
    [DataValue("How many shards it costs each time. Left out, it costs none.", Minimum = 1, Maximum = 400)]
    public int? Shards { get; init; }

    /// <summary>Gets whether the card is exhausted for it.</summary>
    [DataValue("Put true when the card is exhausted for it. So it must not be exhausted, and a card that fights must not have come in this turn.")]
    public bool? Exhausts { get; init; }

    /// <summary>Gets whether the card can do it only once in each turn.</summary>
    [DataValue("Put true when it can be used only once in each turn. All such abilities of one card count together.")]
    public bool? OncePerTurn { get; init; }

    /// <summary>Gets what it does, in this order.</summary>
    [DataValue("What it does, in this order.")]
    public required IReadOnlyList<CardEffect> Effects { get; init; }
}

/// <summary>An ability that holds as long as its card is on the table, for data files.</summary>
public sealed record AlwaysAbility : CardAbility
{
    /// <summary>Gets what holds.</summary>
    [DataValue("What holds as long as the card is on the table.")]
    public required IReadOnlyList<LastingEffect> Effects { get; init; }
}

/// <summary>When a <see cref="MomentAbility"/> begins, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<AbilityMoment>))]
public enum AbilityMoment
{
    /// <summary>The card was played, or came onto the table in another way.</summary>
    Played,

    /// <summary>The card was destroyed or sacrificed.</summary>
    Dies,

    /// <summary>A turn of its player has begun.</summary>
    TurnBegins,

    /// <summary>A turn of its player is about to end.</summary>
    TurnEnds,

    /// <summary>The card attacks.</summary>
    Attacks,

    /// <summary>The card took damage.</summary>
    Damaged,

    /// <summary>The card blocks.</summary>
    Blocks,

    /// <summary>The card dealt damage to the other player in a fight.</summary>
    HitsPlayer,

    /// <summary>Another card that fights came onto the table on its side.</summary>
    AllyEnters,

    /// <summary>Another card that fights was destroyed or sacrificed on its side.</summary>
    AllyDies,

    /// <summary>A card that fights was destroyed or sacrificed on the other side.</summary>
    EnemyDies,

    /// <summary>Its player played a card that is used up and is no reaction.</summary>
    SpellPlayed,

    /// <summary>Its player put a shard down from the hand.</summary>
    ShardPut,
}

/// <summary>What has to be true for an ability, for data files. When it says several things, all of them have to be true.</summary>
public sealed record AbilityCondition
{
    /// <summary>Gets what is counted, or null.</summary>
    [DataValue("What is counted, from the side of the card. It needs 'atLeast' or 'atMost' or both.")]
    public AbilityCount? Count { get; init; }

    /// <summary>Gets how many there have to be at least, or null.</summary>
    [DataValue("How many there have to be at least.", Minimum = 0, Maximum = 9999)]
    public int? AtLeast { get; init; }

    /// <summary>Gets how many there can be at most, or null.</summary>
    [DataValue("How many there can be at most.", Minimum = 0, Maximum = 9999)]
    public int? AtMost { get; init; }

    /// <summary>Gets whether it has to be a turn of the player of the card, or one of the other player, or null for any.</summary>
    [DataValue("Put true when it has to be a turn of the player of the card, and false for a turn of the other player. Left out, it can be any.")]
    public bool? IsOwnTurn { get; init; }
}

/// <summary>Something that an ability counts, always from the side on which its card is now, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<AbilityCount>))]
public enum AbilityCount
{
    /// <summary>The own cards on the table that fight. The card itself counts too.</summary>
    Allies,

    /// <summary>The cards of the other side on the table that fight.</summary>
    Enemies,

    /// <summary>The cards in the own hand.</summary>
    CardsInHand,

    /// <summary>The cards in the own graveyard.</summary>
    CardsInGraveyard,

    /// <summary>The own shards, whether they are spent or not.</summary>
    Shards,

    /// <summary>The own life.</summary>
    Life,
}
