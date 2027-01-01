// 270101_code
// 270101_documentation
namespace Shvlchck.CardViews;

/// <summary>What can be seen and heard when cards move.</summary>
public enum CardMomentKind
{
    /// <summary>A card set off to another place, such as when it is drawn.</summary>
    SetOff = 0,

    /// <summary>A card came to the place where it belongs.</summary>
    Arrived = 1,

    /// <summary>A card was turned over where it lies.</summary>
    TurnedOver = 2,
}

/// <summary>Something that can be seen now, such as for a sound. The rules were there earlier.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="From">The number of the place that the card left.</param>
/// <param name="To">The number of the place to which it goes. For a card that was turned over, it is the same.</param>
public readonly record struct CardMoment(CardMomentKind Kind, int From, int To);
