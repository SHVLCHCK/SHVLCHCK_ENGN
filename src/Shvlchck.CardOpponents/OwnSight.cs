// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardOpponents;

/// <summary>What the opponent sees at the moment of one choice, sorted for it. It is made anew for each choice.</summary>
internal sealed class OwnSight
{
    /// <summary>The last fifths and halves of a life depend on how much it was, so that everything fits games with any life.</summary>
    private readonly int lifeAtStart;

    public OwnSight(MatchView view)
    {
        View = view;
        Side = view.Side!.Value;
        lifeAtStart = view.Catalog.Rules.Life;
        Hand = Read(view.Places.GetHand(Side));
        Graveyard = Read(view.Places.GetGraveyard(Side));
        Allies = ReadFighters(Side);
        Enemies = ReadFighters(OtherSide);
        ShardCount = view.Cards.Count(view.Places.GetShards(Side));
    }

    public MatchView View { get; }

    public int Side { get; }

    public int OtherSide => 1 - Side;

    public MatchJudge Judge => View.Judge;

    public CardRulesFile Rules => View.Catalog.Rules;

    public IReadOnlyList<MatchCard> Hand { get; }

    public IReadOnlyList<MatchCard> Graveyard { get; }

    /// <summary>The own cards on the table that fight, in the order in which they lie there.</summary>
    public IReadOnlyList<MatchCard> Allies { get; }

    /// <summary>The cards of the other side on the table that fight.</summary>
    public IReadOnlyList<MatchCard> Enemies { get; }

    /// <summary>The own shards, whether they are spent or not.</summary>
    public int ShardCount { get; }

    public int Life => View.GetLife(Side);

    public int OtherLife => View.GetLife(OtherSide);

    /// <summary>Whether this side can still attack in this turn, if somebody is there for it. A game without fights never can.</summary>
    public bool CanStillAttack => View.Phase == MatchPhase.Turn
        && Rules.Kinds.Values.Any(kind => kind.Fights == true)
        && View.Check(MatchChoice.Attack()) == MatchRefusal.None;

    /// <summary>A part of the life with which everybody began, in percent and rounded down.</summary>
    public int GetPartOfLife(int percent)
    {
        return lifeAtStart * percent / 100;
    }

    public int CountShardsOfGroup(string? group)
    {
        return Enumerable.Range(0, ShardCount).Count(index => View.GetShard(Side, index).Group == group);
    }

    public int CountHand(int side)
    {
        return View.Cards.Count(View.Places.GetHand(side));
    }

    public int CountDeck(int side)
    {
        return View.Cards.Count(View.Places.GetDeck(side));
    }

    public IReadOnlyList<MatchCard> ReadAttackers()
    {
        return [.. View.Attackers.ToArray().Select(card => View.GetCard(card)!.Value)];
    }

    private MatchCard[] ReadFighters(int side)
    {
        IEnumerable<int> rows = Rules.Kinds.Where(kind => kind.Value.Fights == true).Select(kind => View.Places.GetRow(side, kind.Key)).Distinct();
        return [.. rows.SelectMany(Read)];
    }

    private MatchCard[] Read(int place)
    {
        return [.. View.Cards.GetCards(place).ToArray().Select(card => View.GetCard(card!.Value)!.Value)];
    }
}
