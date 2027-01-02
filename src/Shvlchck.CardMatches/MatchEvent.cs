// 270102_code
// 270102_documentation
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

    /// <summary>Gets whom an ability has as its chosen target, or null when it has none.</summary>
    public MatchTarget? Target { get; init; }

    /// <summary>Gets how much it was, such as the damage or the number of the turn.</summary>
    public int Amount { get; init; }

    /// <summary>Gets how much the health changed, for <see cref="MatchEventKind.NumbersChanged"/>.</summary>
    public int HealthAmount { get; init; }

    /// <summary>Gets whether two cards hit each other, or a card hit a player, in a fight. Other damage comes from an ability.</summary>
    public bool IsFromFight { get; init; }

    /// <summary>Gets the keyword that a card got or that did something, or null.</summary>
    public CardKeyword? Keyword { get; init; }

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

    /// <summary>
    /// An ability of a card does something now, and what follows is its work. <see cref="MatchEvent.Amount"/> is its place in
    /// <see cref="PrintedCard.Abilities"/>, and <see cref="MatchEvent.Target"/> whom it was aimed at. A token that is gone has no number any more.
    /// </summary>
    AbilityBegan,

    /// <summary>
    /// The attack of a card of the side changed by <see cref="MatchEvent.Amount"/>, and its health by <see cref="MatchEvent.HealthAmount"/>.
    /// </summary>
    NumbersChanged,

    /// <summary>A card of the side got the keyword <see cref="MatchEvent.Keyword"/>.</summary>
    KeywordGiven,

    /// <summary>A card of the side was exhausted by an ability, or to use one.</summary>
    Exhausted,

    /// <summary>The side lost a card from its hand. Everybody sees which one.</summary>
    CardDiscarded,

    /// <summary>A card from the top of the deck of the side was put into the graveyard.</summary>
    CardPutAwayFromDeck,

    /// <summary>The side looked for a card in its deck and took it into its hand. Only the side itself knows which one.</summary>
    CardFound,

    /// <summary>The side found a card in its deck, but its hand was full. So the card was put away, and everybody saw it.</summary>
    CardFoundTooMany,

    /// <summary>The deck of the side was shuffled after somebody looked for a card in it.</summary>
    DeckShuffled,

    /// <summary>A card of the side came back from the graveyard into the hand.</summary>
    BroughtBackToHand,

    /// <summary>A card of the side comes back from the graveyard. It enters next.</summary>
    BroughtBackToTable,

    /// <summary>The side got <see cref="MatchEvent.Amount"/> shards that are there only in this turn.</summary>
    ExtraShardsAdded,

    /// <summary>
    /// A card from the deck of the side became a shard. Only the side itself knows which one, and everybody sees its <see cref="MatchEvent.Group"/>.
    /// </summary>
    ShardAddedFromDeck,

    /// <summary>Abilities began each other without end, so the match stopped them. Change one of the cards.</summary>
    AbilitiesStopped,

    /// <summary>
    /// The keyword <see cref="MatchEvent.Keyword"/> of a card made a difference, such as armor that stopped <see cref="MatchEvent.Amount"/> damage.
    /// <see cref="MatchEvent.Other"/> is the card with which it has to do, if there is one. What came of it has an event of its own.
    /// </summary>
    /// <remarks>
    /// There is none for <see cref="CardKeyword.Shielded"/> and <see cref="CardKeyword.SurvivesOnce"/>, because <see cref="DamageStopped"/> and
    /// <see cref="Survived"/> say it, and none for <see cref="CardKeyword.CannotBeChosen"/>, which only holds.
    /// </remarks>
    KeywordWorked,

    /// <summary>The side played a card that keeps <see cref="MatchEvent.Amount"/> of its shards spent in its next turn.</summary>
    ShardsLocked,

    /// <summary>The match is over, and the side has won. In a draw, there is no side.</summary>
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
