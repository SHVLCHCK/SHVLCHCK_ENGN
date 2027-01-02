// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Something that a side chooses to do in a match. Make one with the methods of this type.</summary>
public sealed record MatchChoice
{
    /// <summary>Gets what it is.</summary>
    [DataValue("What it is.")]
    public required MatchChoiceKind Kind { get; init; }

    /// <summary>Gets the number of the card that is played, put down or used, or null.</summary>
    [DataValue("The number of the card, for 'play', 'putShard' and 'useAbility'.", Minimum = 0)]
    public int? Card { get; init; }

    /// <summary>Gets which ability of the card is used, or null.</summary>
    [DataValue("Which ability of the card it is, for 'useAbility'. The first one in the card file is 0.", Minimum = 0)]
    public int? Ability { get; init; }

    /// <summary>Gets the target of the card or the ability, or null when it has none.</summary>
    [DataValue("The target that was chosen, for 'play' and 'useAbility'. Left out, there is none.")]
    public MatchTarget? Target { get; init; }

    /// <summary>Gets the numbers of the cards that attack, or null.</summary>
    [DataValue("The numbers of the cards that attack, for 'attack'.", Minimum = 0)]
    public IReadOnlyList<int>? Attackers { get; init; }

    /// <summary>Gets who blocks whom, or null.</summary>
    [DataValue("Who blocks whom, for 'block'. Blockers of the same attacker take its damage in this order.")]
    public IReadOnlyList<MatchBlock>? Blocks { get; init; }

    /// <summary>Keeps the first hand.</summary>
    /// <returns>The choice.</returns>
    public static MatchChoice KeepHand()
    {
        return new MatchChoice { Kind = MatchChoiceKind.KeepHand };
    }

    /// <summary>Puts the first hand back into the deck, and draws another one.</summary>
    /// <returns>The choice.</returns>
    public static MatchChoice PutHandBack()
    {
        return new MatchChoice { Kind = MatchChoiceKind.PutHandBack };
    }

    /// <summary>Puts a card from the hand down as a shard, to pay with it.</summary>
    /// <param name="card">The number of the card.</param>
    /// <returns>The choice.</returns>
    public static MatchChoice PutShard(int card)
    {
        return new MatchChoice { Kind = MatchChoiceKind.PutShard, Card = card };
    }

    /// <summary>Plays a card from the hand, also a reaction.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="target">The target, or null. <see cref="MatchView.ListTargets"/> says which ones there are.</param>
    /// <returns>The choice.</returns>
    public static MatchChoice Play(int card, MatchTarget? target = null)
    {
        return new MatchChoice { Kind = MatchChoiceKind.Play, Card = card, Target = target };
    }

    /// <summary>Uses an ability of a card on the table.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="ability">Its place in <see cref="PrintedCard.Abilities"/>, from 0.</param>
    /// <param name="target">The target, or null. <see cref="MatchView.ListTargets"/> says which ones there are.</param>
    /// <returns>The choice.</returns>
    public static MatchChoice UseAbility(int card, int ability, MatchTarget? target = null)
    {
        return new MatchChoice { Kind = MatchChoiceKind.UseAbility, Card = card, Ability = ability, Target = target };
    }

    /// <summary>Attacks with any number of cards at once. A side can do this once in its turn.</summary>
    /// <param name="attackers">The numbers of the cards. With none, the side gives up the attack of this turn.</param>
    /// <returns>The choice.</returns>
    public static MatchChoice Attack(params IReadOnlyList<int> attackers)
    {
        return new MatchChoice { Kind = MatchChoiceKind.Attack, Attackers = [.. attackers] };
    }

    /// <summary>Plays no reaction any more against this attack.</summary>
    /// <returns>The choice.</returns>
    public static MatchChoice StopReacting()
    {
        return new MatchChoice { Kind = MatchChoiceKind.StopReacting };
    }

    /// <summary>Says who blocks whom. Each card can block once, and any number can block the same attacker.</summary>
    /// <param name="blocks">The blocks. Blockers of the same attacker take its damage in this order. None lets everybody through.</param>
    /// <returns>The choice.</returns>
    public static MatchChoice Block(params IReadOnlyList<MatchBlock> blocks)
    {
        return new MatchChoice { Kind = MatchChoiceKind.Block, Blocks = [.. blocks] };
    }

    /// <summary>Ends the turn.</summary>
    /// <returns>The choice.</returns>
    public static MatchChoice EndTurn()
    {
        return new MatchChoice { Kind = MatchChoiceKind.EndTurn };
    }

    /// <summary>Says whether two choices are the same, also when their lists are different objects.</summary>
    /// <param name="other">The other choice.</param>
    public bool Equals(MatchChoice? other)
    {
        return other is not null
            && Kind == other.Kind
            && Card == other.Card
            && Ability == other.Ability
            && Target == other.Target
            && (Attackers ?? []).SequenceEqual(other.Attackers ?? [])
            && (Blocks ?? []).SequenceEqual(other.Blocks ?? []);
    }

    /// <summary>Gives a number that is the same for two equal choices.</summary>
    /// <returns>The number.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, Card, Ability, Target, Attackers?.Count ?? 0, Blocks?.Count ?? 0);
    }

    /// <summary>Writes the choice down with numbers, for messages and tests. It never says what is printed on a card.</summary>
    /// <returns>The text, such as <c>Play 12</c>.</returns>
    public override string ToString()
    {
        string cards = Kind switch
        {
            MatchChoiceKind.Attack => string.Join(", ", Attackers ?? []),
            MatchChoiceKind.Block => string.Join(", ", (Blocks ?? []).Select(block => $"{block.Blocker} blocks {block.Attacker}")),
            MatchChoiceKind.UseAbility => $"{Card} number {Ability}",
            _ => $"{Card}",
        };
        cards += Target is MatchTarget target ? $" on {target}" : "";
        return cards.Length == 0 ? $"{Kind}" : $"{Kind} {cards}";
    }
}

/// <summary>That one card blocks another one.</summary>
public readonly record struct MatchBlock
{
    /// <summary>Says who blocks whom.</summary>
    /// <param name="blocker">The number of the card that blocks.</param>
    /// <param name="attacker">The number of the card that attacks.</param>
    [JsonConstructor]
    public MatchBlock(int blocker, int attacker)
    {
        Blocker = blocker;
        Attacker = attacker;
    }

    /// <summary>Gets the number of the card that blocks.</summary>
    [DataValue("The number of the card that blocks.", Minimum = 0)]
    public int Blocker { get; init; }

    /// <summary>Gets the number of the card that attacks.</summary>
    [DataValue("The number of the card that attacks.", Minimum = 0)]
    public int Attacker { get; init; }
}

/// <summary>What a <see cref="MatchChoice"/> does.</summary>
[JsonConverter(typeof(DataEnumConverter<MatchChoiceKind>))]
public enum MatchChoiceKind
{
    /// <summary>Keeps the first hand.</summary>
    KeepHand,

    /// <summary>Puts the first hand back and draws another one.</summary>
    PutHandBack,

    /// <summary>Puts a card down as a shard.</summary>
    PutShard,

    /// <summary>Plays a card from the hand.</summary>
    Play,

    /// <summary>Uses an ability of a card on the table.</summary>
    UseAbility,

    /// <summary>Attacks.</summary>
    Attack,

    /// <summary>Plays no reaction any more against this attack.</summary>
    StopReacting,

    /// <summary>Says who blocks whom.</summary>
    Block,

    /// <summary>Ends the turn.</summary>
    EndTurn,
}
