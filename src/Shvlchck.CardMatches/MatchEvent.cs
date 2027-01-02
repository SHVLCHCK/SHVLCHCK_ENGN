// 270101_code
// 270101_documentation
using Shvlchck.Cards;

namespace Shvlchck.CardMatches;

/// <summary>Something that happened in a match, as one side saw it, for pictures, sounds and a log. They come in the order in which they happened.</summary>
public readonly record struct MatchEvent
{
    /// <summary>Gets what happened. It says which of the others mean something.</summary>
    public required MatchEventKind Kind { get; init; }

    /// <summary>Gets the side that it is about: the one that did it, whose card it is, or that won. It is null for a draw.</summary>
    public int? Side { get; init; }

    /// <summary>Gets the number of the card, or null when there is none or when the side that looks must not know it.</summary>
    public int? Card { get; init; }

    /// <summary>Gets what is printed on the card, or null like <see cref="Card"/>. It stays right when the card is hidden or gone later.</summary>
    public PrintedCard? Printed { get; init; }

    /// <summary>Gets the number of the other card, such as the one that dealt the damage, or null when there is none.</summary>
    public int? Other { get; init; }

    /// <summary>Gets what is printed on the other card, or null like <see cref="Other"/>.</summary>
    public PrintedCard? OtherPrinted { get; init; }

    /// <summary>Gets how much it was, such as the damage or the number of the turn.</summary>
    public int Amount { get; init; }

    /// <summary>Gets the group of a new shard. Everybody sees it.</summary>
    public string? Group { get; init; }

    /// <summary>Gets why the match is over.</summary>
    public MatchEnd End { get; init; }
}

/// <summary>What a <see cref="MatchEvent"/> is about.</summary>
public enum MatchEventKind
{
    /// <summary>The side kept its first hand.</summary>
    HandKept,

    /// <summary>The side put its first hand back and drew <see cref="MatchEvent.Amount"/> cards.</summary>
    HandPutBack,

    /// <summary>The turn of the side began. <see cref="MatchEvent.Amount"/> is its number. Its cards and shards are ready again.</summary>
    TurnBegan,

    /// <summary>The turn of the side is over.</summary>
    TurnEnded,

    /// <summary>The side drew a card. Only the side itself knows which one.</summary>
    CardDrawn,

    /// <summary>The side drew a card, but its hand was full. So the card was put away, and everybody saw it.</summary>
    CardDrawnTooMany,

    /// <summary>The side put a card down as a shard. Only the side itself knows which one, and everybody sees its <see cref="MatchEvent.Group"/>.</summary>
    ShardPut,

    /// <summary>The side played a card. What comes of it follows.</summary>
    CardPlayed,

    /// <summary>A token was made for the side. It enters next.</summary>
    TokenMade,

    /// <summary>A copy of <see cref="MatchEvent.Other"/> was made for the side. It enters next.</summary>
    CopyMade,

    /// <summary>A card of the side came onto the table.</summary>
    CardEntered,

    /// <summary>A card of the side attacks.</summary>
    Attacked,

    /// <summary>A card of the side blocks the attacker <see cref="MatchEvent.Other"/>.</summary>
    Blocked,

    /// <summary>A card of the side took <see cref="MatchEvent.Amount"/> damage from <see cref="MatchEvent.Other"/>.</summary>
    CardDamaged,

    /// <summary>A card of the side was shielded, so that the damage from <see cref="MatchEvent.Other"/> did nothing.</summary>
    DamageStopped,

    /// <summary>A card of the side lost <see cref="MatchEvent.Amount"/> of its damage.</summary>
    CardHealed,

    /// <summary>The side took <see cref="MatchEvent.Amount"/> damage from <see cref="MatchEvent.Other"/>.</summary>
    PlayerDamaged,

    /// <summary>The side got <see cref="MatchEvent.Amount"/> life.</summary>
    PlayerHealed,

    /// <summary>A card of the side would have been destroyed, but is there with all of its health.</summary>
    Survived,

    /// <summary>A card of the side was destroyed.</summary>
    Destroyed,

    /// <summary>A card of the side was given up, such as the oldest one when a new one needs its place.</summary>
    Sacrificed,

    /// <summary>A card of the side went back to the hand of its owner. When that hand was full, it was put away.</summary>
    ReturnedToHand,

    /// <summary>A token or a copy left the table, and so the match.</summary>
    TokenLeft,

    /// <summary>The side took over a card of the other side.</summary>
    SideChanged,

    /// <summary>A card of the side was frozen.</summary>
    Frozen,

    /// <summary>A card of the side does not attack any more.</summary>
    LeftFight,

    /// <summary>The match is over, and the side has won.</summary>
    MatchEnded,
}

/// <summary>An event with who could see its card when it happened.</summary>
internal readonly record struct WrittenEvent(MatchEvent Event, CardSight Sight)
{
    /// <summary>What one side may know about it.</summary>
    public MatchEvent ShowTo(int? side)
    {
        bool canSee = Sight == CardSight.Everybody || (Sight == CardSight.Owner && side is not null && side == Event.Side);
        return canSee ? Event : Event with { Card = null, Printed = null };
    }
}
