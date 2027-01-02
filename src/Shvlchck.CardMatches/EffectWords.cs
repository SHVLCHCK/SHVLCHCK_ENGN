// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>The words for what abilities do, for data files. A game needs only those that its cards use.</summary>
public sealed record EffectWords
{
    /// <summary>Gets the words for dealing damage, or null.</summary>
    [DataValue("For 'damage', such as 'deal {amount} damage to {target}'.")]
    public CountedText? Damage { get; init; }

    /// <summary>Gets the words for damage that heals the player of the card, or null.</summary>
    [DataValue("For 'damage' with 'healsYou', such as 'deal {amount} damage to {target} and restore that much to you'.")]
    public CountedText? DamageThatHeals { get; init; }

    /// <summary>Gets the words for healing, or null.</summary>
    [DataValue("For 'heal', such as 'restore {amount} health to {target}'.")]
    public CountedText? Heal { get; init; }

    /// <summary>Gets the words for another attack and health that stay, or null.</summary>
    [DataValue("For 'strengthen', such as 'give {target} {attack}/{health} permanently'. The numbers have a plus or a minus.")]
    public CountedText? Strengthen { get; init; }

    /// <summary>Gets the words for another attack and health for this turn, or null.</summary>
    [DataValue("For 'strengthen' with 'thisTurn', such as '{target} gets {attack}/{health} this turn'.")]
    public CountedText? StrengthenThisTurn { get; init; }

    /// <summary>Gets the words for another attack and health that always hold, or null.</summary>
    [DataValue("For 'strengthen' in an ability that always holds, such as '{target} gets {attack}/{health}'.")]
    public CountedText? StrengthenAlways { get; init; }

    /// <summary>Gets the words for a keyword that stays, or null.</summary>
    [DataValue("For 'giveKeyword', such as '{target} gains {keyword}'.")]
    public CountedText? GiveKeyword { get; init; }

    /// <summary>Gets the words for a keyword for this turn, or null.</summary>
    [DataValue("For 'giveKeyword' with 'thisTurn', such as '{target} gains {keyword} this turn'.")]
    public CountedText? GiveKeywordThisTurn { get; init; }

    /// <summary>Gets the words for a keyword that always holds, or null.</summary>
    [DataValue("For 'giveKeyword' in an ability that always holds, such as '{target} has {keyword}'.")]
    public CountedText? GiveKeywordAlways { get; init; }

    /// <summary>Gets the words for destroying, or null.</summary>
    [DataValue("For 'destroy', such as 'destroy {target}'.")]
    public CountedText? Destroy { get; init; }

    /// <summary>Gets the words for sacrificing, or null.</summary>
    [DataValue("For 'sacrifice', such as 'sacrifice {target}'.")]
    public CountedText? Sacrifice { get; init; }

    /// <summary>Gets the words for giving back to the hand, or null.</summary>
    [DataValue("For 'returnToHand', such as 'return {target} to its owner's hand'.")]
    public CountedText? ReturnToHand { get; init; }

    /// <summary>Gets the words for exhausting, or null.</summary>
    [DataValue("For 'exhaust', such as 'exhaust {target}'.")]
    public CountedText? Exhaust { get; init; }

    /// <summary>Gets the words for freezing, or null.</summary>
    [DataValue("For 'freeze', such as 'freeze {target}'.")]
    public CountedText? Freeze { get; init; }

    /// <summary>Gets the words for taking out of the fight, or null.</summary>
    [DataValue("For 'leaveFight', such as 'remove {target} from the fight'.")]
    public CountedText? LeaveFight { get; init; }

    /// <summary>Gets the words for taking over, or null.</summary>
    [DataValue("For 'takeOver', such as 'take control of {target}'.")]
    public CountedText? TakeOver { get; init; }

    /// <summary>Gets the words for copying, or null.</summary>
    [DataValue("For 'copy', such as 'create a copy of {target}'.")]
    public CountedText? Copy { get; init; }

    /// <summary>Gets the words for fighting, or null.</summary>
    [DataValue("For 'fight', such as 'this creature fights {target}'.")]
    public CountedText? Fight { get; init; }

    /// <summary>Gets the words for making tokens, or null.</summary>
    [DataValue("For 'makeTokens', such as 'summon {token}' for one and 'summon {amount} {token}' for many. The token has its words in 'tokens'.")]
    public CountedText? MakeTokens { get; init; }

    /// <summary>Gets the words for tokens for the other player, or null.</summary>
    [DataValue("For 'makeTokens' with the other player, such as 'the enemy gets {token}'.")]
    public CountedText? OtherGetsTokens { get; init; }

    /// <summary>Gets the words for drawing, or null.</summary>
    [DataValue("For 'draw', such as 'draw {amount} card' and 'draw {amount} cards'.")]
    public CountedText? Draw { get; init; }

    /// <summary>Gets the words for drawing by the other player, or null.</summary>
    [DataValue("For 'draw' with the other player, such as 'the enemy draws {amount} card'.")]
    public CountedText? OtherDraws { get; init; }

    /// <summary>Gets the words for discarding, or null.</summary>
    [DataValue("For 'discard' with the player of the card, such as 'discard {amount} card at random'.")]
    public CountedText? Discard { get; init; }

    /// <summary>Gets the words for discarding by the other player, or null.</summary>
    [DataValue("For 'discard' with the other player, such as 'the enemy discards {amount} card at random'.")]
    public CountedText? OtherDiscards { get; init; }

    /// <summary>Gets the words for putting cards of the own deck away, or null.</summary>
    [DataValue("For 'putAwayFromDeck' with the player of the card, such as 'put the top {amount} cards of your deck into your graveyard'.")]
    public CountedText? PutAwayFromDeck { get; init; }

    /// <summary>Gets the words for putting cards of the other deck away, or null.</summary>
    [DataValue("For 'putAwayFromDeck' with the other player, such as 'the enemy puts the top {amount} cards of their deck into their graveyard'.")]
    public CountedText? OtherPutsAway { get; init; }

    /// <summary>Gets the words for finding a card in the deck, or null.</summary>
    [DataValue("For 'findInDeck', such as 'search your deck for {cards} and add it to your hand'. The cards have their words in 'kinds' and 'limits'.")]
    public CountedText? FindInDeck { get; init; }

    /// <summary>Gets the words for bringing a card back to the hand, or null.</summary>
    [DataValue("For 'bringBackToHand', such as 'return {cards} from your graveyard to your hand'.")]
    public CountedText? BringBackToHand { get; init; }

    /// <summary>Gets the words for bringing a card back to the table, or null.</summary>
    [DataValue("For 'bringBackToTable', such as 'return {cards} from your graveyard to play'.")]
    public CountedText? BringBackToTable { get; init; }

    /// <summary>Gets the words for shards for this turn, or null.</summary>
    [DataValue("For 'addExtraShards', such as 'gain {amount} extra shard this turn'.")]
    public CountedText? AddExtraShards { get; init; }

    /// <summary>Gets the words for shards from the deck, or null.</summary>
    [DataValue("For 'addShardsFromDeck', such as 'put the top card of your deck down as a shard'.")]
    public CountedText? AddShardsFromDeck { get; init; }

    /// <summary>Gets the words for own cards that cost less, or null.</summary>
    [DataValue("For 'changeCost' below 0 with the player of the card, such as 'your {cards} cost {amount} less'.")]
    public CountedText? CostLess { get; init; }

    /// <summary>Gets the words for own cards that cost more, or null.</summary>
    [DataValue("For 'changeCost' above 0 with the player of the card, such as 'your {cards} cost {amount} more'.")]
    public CountedText? CostMore { get; init; }

    /// <summary>Gets the words for cards of the other player that cost less, or null.</summary>
    [DataValue("For 'changeCost' below 0 with the other player, such as 'enemy {cards} cost {amount} less'.")]
    public CountedText? OtherCostLess { get; init; }

    /// <summary>Gets the words for cards of the other player that cost more, or null.</summary>
    [DataValue("For 'changeCost' above 0 with the other player, such as 'enemy {cards} cost {amount} more'.")]
    public CountedText? OtherCostMore { get; init; }
}
