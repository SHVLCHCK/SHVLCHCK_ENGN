// 270101_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>One thing that an ability does when it takes place, for data files. There is a type for each.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = ActionName)]
[JsonDerivedType(typeof(DamageEffect), "damage")]
[JsonDerivedType(typeof(HealEffect), "heal")]
[JsonDerivedType(typeof(StrengthenEffect), "strengthen")]
[JsonDerivedType(typeof(GiveKeywordEffect), "giveKeyword")]
[JsonDerivedType(typeof(DestroyEffect), "destroy")]
[JsonDerivedType(typeof(SacrificeEffect), "sacrifice")]
[JsonDerivedType(typeof(ReturnToHandEffect), "returnToHand")]
[JsonDerivedType(typeof(ExhaustEffect), "exhaust")]
[JsonDerivedType(typeof(FreezeEffect), "freeze")]
[JsonDerivedType(typeof(LeaveFightEffect), "leaveFight")]
[JsonDerivedType(typeof(TakeOverEffect), "takeOver")]
[JsonDerivedType(typeof(CopyEffect), "copy")]
[JsonDerivedType(typeof(FightEffect), "fight")]
[JsonDerivedType(typeof(MakeTokensEffect), "makeTokens")]
[JsonDerivedType(typeof(DrawEffect), "draw")]
[JsonDerivedType(typeof(DiscardEffect), "discard")]
[JsonDerivedType(typeof(PutAwayFromDeckEffect), "putAwayFromDeck")]
[JsonDerivedType(typeof(FindInDeckEffect), "findInDeck")]
[JsonDerivedType(typeof(BringBackToHandEffect), "bringBackToHand")]
[JsonDerivedType(typeof(BringBackToTableEffect), "bringBackToTable")]
[JsonDerivedType(typeof(AddExtraShardsEffect), "addExtraShards")]
[JsonDerivedType(typeof(AddShardsFromDeckEffect), "addShardsFromDeck")]
public abstract record CardEffect
{
    internal const string ActionName = "do";

    private protected CardEffect()
    {
    }
}

/// <summary>An effect that does something to cards on the table, for data files.</summary>
public abstract record CardsEffect : CardEffect
{
    private protected CardsEffect()
    {
    }

    /// <summary>Gets the cards to which it happens.</summary>
    [DataValue(
        "To which cards it happens. The player chooses one of those that begin with 'chosen' for a card that is played and an ability that is used. "
            + "Otherwise the match chooses it. All chosen ones of an ability are the same card.")]
    public required CardTarget Target { get; init; }

    /// <summary>Gets the names of the kinds for <see cref="CardTarget.ChosenEnemyOfKind"/>, or null.</summary>
    [DataValue("The kinds of cards that 'chosenEnemyOfKind' can be, with names from 'kinds' in the rules. Only for that target.")]
    public IReadOnlyList<string>? TargetKinds { get; init; }
}

/// <summary>Deals damage, for data files.</summary>
public sealed record DamageEffect : CardEffect
{
    /// <summary>Gets how much damage it is.</summary>
    [DataValue("How much damage it is.", Minimum = 1, Maximum = 9999)]
    public required int Amount { get; init; }

    /// <summary>Gets what is counted, or null.</summary>
    [DataValue("The amount counts once for each of these. Leave it out for an amount that is always the same.")]
    public AbilityCount? ForEach { get; init; }

    /// <summary>Gets who takes it.</summary>
    [DataValue("Who takes it. One that begins with 'chosen' is chosen by the player for a card that is played and an ability that is used.")]
    public required EffectTarget Target { get; init; }

    /// <summary>Gets whether its player gets as much life as it really dealt.</summary>
    [DataValue("Put true when the player of the card gets as much life as the damage that was really dealt.")]
    public bool? HealsYou { get; init; }
}

/// <summary>Takes damage away from cards and gives players life, for data files.</summary>
public sealed record HealEffect : CardEffect
{
    /// <summary>Gets how much it is.</summary>
    [DataValue("How much damage a card loses at most, and how much life a player gets. Life has no limit.", Minimum = 1, Maximum = 9999)]
    public required int Amount { get; init; }

    /// <summary>Gets what is counted, or null.</summary>
    [DataValue("The amount counts once for each of these. Leave it out for an amount that is always the same.")]
    public AbilityCount? ForEach { get; init; }

    /// <summary>Gets who gets it.</summary>
    [DataValue("Who gets it. One that begins with 'chosen' is chosen by the player for a card that is played and an ability that is used.")]
    public required EffectTarget Target { get; init; }
}

/// <summary>Changes the attack and the health of cards, for data files.</summary>
public sealed record StrengthenEffect : CardsEffect
{
    /// <summary>Gets how much the attack changes, or null for nothing.</summary>
    [DataValue("How much more attack they have. Below 0 it is less.", Minimum = -9999, Maximum = 9999)]
    public int? Attack { get; init; }

    /// <summary>Gets how much the health changes, or null for nothing.</summary>
    [DataValue("How much more health they have. Below 0 it is less, and a card without any is gone.", Minimum = -9999, Maximum = 9999)]
    public int? Health { get; init; }

    /// <summary>Gets what is counted, or null.</summary>
    [DataValue("Both numbers count once for each of these, as it is at that moment. Leave it out for numbers that are always the same.")]
    public AbilityCount? ForEach { get; init; }

    /// <summary>Gets whether it is over at the end of the turn.</summary>
    [DataValue("Put true when it is over at the end of the turn. Left out, it lasts until the card leaves the table.")]
    public bool? ThisTurn { get; init; }
}

/// <summary>Gives cards a keyword, for data files.</summary>
public sealed record GiveKeywordEffect : CardsEffect
{
    /// <summary>Gets the name of the keyword.</summary>
    [DataValue("The keyword, with its name from 'keywords' in the rules.")]
    public required string Keyword { get; init; }

    /// <summary>Gets whether it is over at the end of the turn.</summary>
    [DataValue("Put true when it is over at the end of the turn. Left out, it lasts until the card leaves the table.")]
    public bool? ThisTurn { get; init; }
}

/// <summary>Destroys cards, for data files.</summary>
public sealed record DestroyEffect : CardsEffect;

/// <summary>Destroys cards in such a way that no keyword saves them, for data files.</summary>
public sealed record SacrificeEffect : CardsEffect;

/// <summary>Gives cards back to the hands of their owners, for data files.</summary>
public sealed record ReturnToHandEffect : CardsEffect;

/// <summary>Exhausts cards, for data files.</summary>
public sealed record ExhaustEffect : CardsEffect;

/// <summary>Exhausts cards, also for the next turn of their side, for data files.</summary>
public sealed record FreezeEffect : CardsEffect;

/// <summary>Takes attackers out of the fight, for data files.</summary>
public sealed record LeaveFightEffect : CardsEffect;

/// <summary>Brings cards of the other side onto the own side, for data files.</summary>
public sealed record TakeOverEffect : CardsEffect;

/// <summary>
/// Makes a token that is a copy of each card, for data files. It has only what is printed on the card. Whoever chooses the card, it is never the
/// one with this ability, because the copy would copy itself again.
/// </summary>
public sealed record CopyEffect : CardsEffect;

/// <summary>Lets the card and each other one deal their attack to each other, for data files.</summary>
public sealed record FightEffect : CardsEffect;

/// <summary>Makes tokens, for data files.</summary>
public sealed record MakeTokensEffect : CardEffect
{
    /// <summary>Gets the name of the token in the card files.</summary>
    [DataValue("The name of a card with 'isToken', from any of the card files.")]
    public required string Token { get; init; }

    /// <summary>Gets how many it makes, or null for one.</summary>
    [DataValue("How many it makes, as far as there is room. Left out, it is one.", Minimum = 1, Maximum = 100)]
    public int? Amount { get; init; }

    /// <summary>Gets who gets them, or null for the player of the card.</summary>
    [DataValue("Who gets them. Left out, it is the player of the card.")]
    public AffectedPlayer? Player { get; init; }
}

/// <summary>Lets a player draw cards, for data files.</summary>
public sealed record DrawEffect : CardEffect
{
    /// <summary>Gets how many cards it is.</summary>
    [DataValue("How many cards it is.", Minimum = 1, Maximum = 400)]
    public required int Amount { get; init; }

    /// <summary>Gets what is counted, or null.</summary>
    [DataValue("The amount counts once for each of these. Leave it out for an amount that is always the same.")]
    public AbilityCount? ForEach { get; init; }

    /// <summary>Gets who draws, or null for the player of the card.</summary>
    [DataValue("Who draws. Left out, it is the player of the card.")]
    public AffectedPlayer? Player { get; init; }
}

/// <summary>Takes cards out of a hand by chance, for data files.</summary>
public sealed record DiscardEffect : CardEffect
{
    /// <summary>Gets how many cards it is.</summary>
    [DataValue("How many cards it is. Chance takes one after the other.", Minimum = 1, Maximum = 400)]
    public required int Amount { get; init; }

    /// <summary>Gets who loses them.</summary>
    [DataValue("Who loses them.")]
    public required AffectedPlayer Player { get; init; }
}

/// <summary>Puts cards from the top of a deck into the graveyard, for data files.</summary>
public sealed record PutAwayFromDeckEffect : CardEffect
{
    /// <summary>Gets how many cards it is.</summary>
    [DataValue("How many cards it is. An empty deck hurts nobody here.", Minimum = 1, Maximum = 400)]
    public required int Amount { get; init; }

    /// <summary>Gets whose deck it is.</summary>
    [DataValue("Whose deck it is.")]
    public required AffectedPlayer Player { get; init; }
}

/// <summary>Brings a card of the own deck into the hand, for data files. Chance takes one of all that fit, and the deck is shuffled.</summary>
public sealed record FindInDeckEffect : CardEffect
{
    /// <summary>Gets the names of the kinds that fit, or null for all.</summary>
    [DataValue("The kinds of cards that fit, with names from 'kinds' in the rules. Left out, all fit.")]
    public IReadOnlyList<string>? Kinds { get; init; }

    /// <summary>Gets what it can cost at most, or null for anything.</summary>
    [DataValue("What the card can cost at most. Left out, it can cost anything.", Minimum = 0, Maximum = 400)]
    public int? MostCost { get; init; }

    /// <summary>Gets whether it has to have the same group.</summary>
    [DataValue("Put true when it has to be of the same group as the card with this ability.")]
    public bool? SameGroup { get; init; }
}

/// <summary>An effect that brings a card out of the own graveyard, for data files. It takes the one that costs the most.</summary>
public abstract record BringBackEffect : CardEffect
{
    private protected BringBackEffect()
    {
    }

    /// <summary>Gets the names of the kinds that fit, or null for all.</summary>
    [DataValue("The kinds of cards that fit, with names from 'kinds' in the rules. Left out, all fit that can be there.")]
    public IReadOnlyList<string>? Kinds { get; init; }

    /// <summary>Gets what it can cost at most, or null for anything.</summary>
    [DataValue("What the card can cost at most. Of all that fit, it is the one that costs the most. Left out, it can cost anything.", Minimum = 0, Maximum = 400)]
    public int? MostCost { get; init; }
}

/// <summary>Brings a card from the own graveyard into the hand, for data files.</summary>
public sealed record BringBackToHandEffect : BringBackEffect;

/// <summary>Brings a card from the own graveyard onto the table, for data files.</summary>
public sealed record BringBackToTableEffect : BringBackEffect;

/// <summary>Gives the player of the card shards that are there only in this turn, for data files.</summary>
public sealed record AddExtraShardsEffect : CardEffect
{
    /// <summary>Gets how many it is.</summary>
    [DataValue("How many it is. They are spent first, and go away at the end of the turn.", Minimum = 1, Maximum = 400)]
    public required int Amount { get; init; }
}

/// <summary>Puts cards from the top of the own deck down as shards, for data files.</summary>
public sealed record AddShardsFromDeckEffect : CardEffect
{
    /// <summary>Gets how many it is.</summary>
    [DataValue("How many it is, up to the most shards that a player can have. They do not begin abilities with 'shardPut'.", Minimum = 1, Maximum = 400)]
    public required int Amount { get; init; }
}
