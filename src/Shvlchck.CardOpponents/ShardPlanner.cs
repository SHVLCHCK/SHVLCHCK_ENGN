// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Decides when to put a card down as a shard, and which one the opponent misses the least.</summary>
internal sealed class ShardPlanner
{
    /// <summary>A card that costs so much less than the shards of the next turn is still one that it can play soon.</summary>
    private const int SoonRange = 2;

    /// <summary>A card that costs more than the shards of the next turn and these has to wait very long.</summary>
    private const int LateRange = 4;

    private readonly int alwaysBelow;
    private readonly int mostlyBelow;
    private readonly int mostlyWithCards;
    private readonly int laterWithCards;
    private readonly double forCost;
    private readonly int mostCost;
    private readonly double forNoGroup;
    private readonly double forNeededGroup;
    private readonly double forSoon;
    private readonly double forLate;
    private readonly IReadOnlyDictionary<string, double>? kinds;
    private readonly IReadOnlyDictionary<PrintedCard, double> labels;

    /// <param name="numbers">What the file says, or null for the usual.</param>
    /// <param name="labels">What the label of each card is worth. A card without one is not among them.</param>
    public ShardPlanner(ShardNumbers? numbers, IReadOnlyDictionary<PrintedCard, double> labels)
    {
        alwaysBelow = numbers?.AlwaysBelow ?? 5;
        mostlyBelow = numbers?.MostlyBelow ?? 7;
        mostlyWithCards = numbers?.MostlyWithCards ?? 3;
        laterWithCards = numbers?.LaterWithCards ?? 7;
        forCost = numbers?.Cards?.ForCost ?? 0.5;
        mostCost = numbers?.Cards?.MostCost ?? 6;
        forNoGroup = numbers?.Cards?.ForNoGroup ?? 1.5;
        forNeededGroup = numbers?.Cards?.ForNeededGroup ?? 2.5;
        forSoon = numbers?.Cards?.ForSoon ?? 2.5;
        forLate = numbers?.Cards?.ForLate ?? 3;
        kinds = numbers?.Cards?.Kinds;
        this.labels = labels;
    }

    /// <summary>Gives the card to put down, or null for none.</summary>
    public MatchChoice? Choose(OwnSight sight)
    {
        if (sight.Hand.Count == 0 || sight.View.Check(MatchChoice.PutShard(sight.Hand[0].Number)) != MatchRefusal.None || !WantsShard(sight))
        {
            return null;
        }

        MatchCard least = sight.Hand.OrderBy(card => GetWorthInHand(sight, card.Printed)).ThenBy(card => card.Serial).First();
        return MatchChoice.PutShard(least.Number);
    }

    private bool WantsShard(OwnSight sight)
    {
        return sight.ShardCount < alwaysBelow
            || (sight.ShardCount < mostlyBelow
                ? sight.Hand.Count >= mostlyWithCards
                : sight.Hand.Count >= laterWithCards || sight.Hand.All(card => card.Cost > sight.ShardCount));
    }

    /// <summary>How much better it is to keep a card in the hand than to put it down.</summary>
    private double GetWorthInHand(OwnSight sight, PrintedCard card)
    {
        int next = sight.ShardCount + 1;
        double points = labels.GetValueOrDefault(card) + (Math.Min(card.Cost, mostCost) * forCost) + (kinds?.GetValueOrDefault(card.Kind) ?? 0);
        points += GetPointsOfGroup(sight, card);
        points += card.Cost > 0 && card.Cost <= next && card.Cost >= next - SoonRange ? forSoon : 0;
        return points - (card.Cost > next + LateRange ? forLate : 0);
    }

    private double GetPointsOfGroup(OwnSight sight, PrintedCard card)
    {
        // As a shard, a card without a group helps to play none of the others.
        return sight.Rules.Shards?.CostForEachOfGroup is null ? 0
            : card.Group is null ? forNoGroup
            : sight.CountShardsOfGroup(card.Group) < card.NeededShardsOfGroup ? -forNeededGroup
            : 0;
    }
}
