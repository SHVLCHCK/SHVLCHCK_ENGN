// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Says what effects are worth that change what a player has: cards, shards and tokens.</summary>
internal sealed class PlayerEffectJudge(EffectNumbers? numbers)
{
    /// <summary>A card that does not fit into the hand is put away.</summary>
    private const double ForDrawingTooMany = 1;
    private const double ForOwnDiscard = 1.5;

    /// <summary>The first cards in the own graveyard can come back.</summary>
    private const int UsefulGraveyard = 3;
    private const double ForUsefulGraveyard = 0.5;
    private const double ForShardInPlenty = 1;
    private const double ForCostOfReturn = 0.9;

    private readonly double draw = numbers?.Draw ?? 3.4;
    private readonly double discard = numbers?.Discard ?? 2.4;
    private readonly double putAwayFromDeck = numbers?.PutAwayFromDeck ?? 0.4;
    private readonly double findInDeck = numbers?.FindInDeck ?? 4;
    private readonly double makeTokens = numbers?.MakeTokens ?? 2.4;
    private readonly double addShardsFromDeck = numbers?.AddShardsFromDeck ?? 3.5;
    private readonly double addExtraShards = numbers?.AddExtraShards ?? 5;
    private readonly double bringBackToTable = numbers?.BringBackToTable ?? 3;
    private readonly double bringBackToHand = numbers?.BringBackToHand ?? 3;

    /// <summary>Gives the points.</summary>
    public double GetPoints(in PossibleEffect possible, CardEffect effect)
    {
        OwnSight sight = possible.Sight;
        return effect switch
        {
            DrawEffect drawn => GetPointsOfDrawing(sight, drawn.Player ?? AffectedPlayer.You, drawn.Amount * possible.Count(drawn.ForEach)),
            DiscardEffect { Player: AffectedPlayer.You } lost => -Math.Min(lost.Amount, sight.CountHand(sight.Side)) * ForOwnDiscard,
            DiscardEffect lost => Math.Min(lost.Amount, sight.CountHand(sight.OtherSide)) * discard,
            PutAwayFromDeckEffect { Player: AffectedPlayer.You } => sight.Graveyard.Count < UsefulGraveyard ? ForUsefulGraveyard : 0,
            PutAwayFromDeckEffect put => put.Amount * putAwayFromDeck,
            FindInDeckEffect => findInDeck,
            MakeTokensEffect made => GetPointsOfTokens(sight, made),
            AddShardsFromDeckEffect => HasManyShards(sight) ? ForShardInPlenty : addShardsFromDeck,
            AddExtraShardsEffect added => MakesCardPlayable(sight, added.Amount) ? addExtraShards : 0,
            BringBackToTableEffect back => GetPointsOfReturn(sight, back),
            BringBackToHandEffect back => FindReturning(sight, back) is null ? 0 : bringBackToHand,
            _ => 0,
        };
    }

    private double GetPointsOfDrawing(OwnSight sight, AffectedPlayer player, int amount)
    {
        int side = player == AffectedPlayer.You ? sight.Side : sight.OtherSide;
        bool isLost = sight.Rules.Deck.WhenEmpty == EmptyDeck.Loses && amount > sight.CountDeck(side);
        bool fits = !(sight.CountHand(side) + amount >= sight.Rules.Hand.Most);
        double points = isLost ? -AbilityJudge.WinsTheMatch : fits ? amount * draw : ForDrawingTooMany;
        return side == sight.Side ? points : -points;
    }

    private double GetPointsOfTokens(OwnSight sight, MakeTokensEffect effect)
    {
        int side = effect.Player is null or AffectedPlayer.You ? sight.Side : sight.OtherSide;
        int amount = effect.Amount ?? 1;
        int room = sight.Judge.CountRoom(sight.View.Catalog.Find(effect.Token)!, side) ?? amount;
        return Math.Min(amount, room) * (side == sight.Side ? makeTokens : -makeTokens);
    }

    private static bool HasManyShards(OwnSight sight)
    {
        // With four fifths of them, nearly every card can be played.
        return sight.Rules.Shards is ShardRules rules && sight.ShardCount >= rules.Most * 4 / 5;
    }

    private static bool MakesCardPlayable(OwnSight sight, int amount)
    {
        int ready = sight.View.CountReadyShards(sight.Side);
        return sight.Hand.Any(card => card.Cost > ready && card.Cost <= ready + amount
            && sight.CountShardsOfGroup(card.Printed.Group) >= card.Printed.NeededShardsOfGroup);
    }

    private double GetPointsOfReturn(OwnSight sight, BringBackToTableEffect effect)
    {
        return FindReturning(sight, effect) is PrintedCard card && sight.Judge.CountRoom(card, sight.Side) != 0
            ? bringBackToTable + (card.Cost * ForCostOfReturn)
            : 0;
    }

    /// <summary>Finds the card that would come back, which is the one that costs the most.</summary>
    private static PrintedCard? FindReturning(OwnSight sight, BringBackEffect effect)
    {
        return sight.Graveyard.Select(card => card.Printed)
            .Where(card => effect.Kinds?.Contains(card.Kind) ?? (effect is BringBackToHandEffect || card.KindRules.StaysOnTable))
            .Where(card => !(card.Cost > effect.MostCost))
            .MaxBy(card => card.Cost);
    }
}
