// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Decides whether a first hand is good enough to begin with.</summary>
internal sealed class FirstHandPlanner(FirstHandNumbers? numbers)
{
    private readonly int cheapCost = numbers?.CheapCost ?? 3;
    private readonly int leastCheap = numbers?.LeastCheap ?? 2;
    private readonly int expensiveCost = numbers?.ExpensiveCost ?? 5;
    private readonly int mostExpensive = numbers?.MostExpensive ?? 2;

    public MatchChoice Choose(OwnSight sight)
    {
        // Without shards, every card can be played at once, and what it costs says nothing.
        bool isGood = sight.Rules.Shards is null || IsGood([.. sight.Hand.Select(card => card.Printed)]);
        return !isGood && sight.View.Check(MatchChoice.PutHandBack()) == MatchRefusal.None ? MatchChoice.PutHandBack() : MatchChoice.KeepHand();
    }

    private bool IsGood(IReadOnlyList<PrintedCard> hand)
    {
        int cheap = hand.Count(card => card.Cost <= cheapCost && card.KindRules.IsReaction != true);
        return cheap >= leastCheap && hand.Count(card => card.Cost >= expensiveCost) <= mostExpensive;
    }
}
