// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Writes what a side sees of a match into the state of a game.</summary>
internal static class MatchReport
{
    public static void Write(MatchView view, GameState state)
    {
        state.Add("turn", view.Turn);
        state.Add("phase", view.Phase);
        state.Add("activeSide", view.ActiveSide);
        state.Add("chooser", view.Chooser);
        state.Add("end", view.End);

        if (view.Winner is int winner)
        {
            state.Add("winner", winner);
        }

        state.AddList("sides", Enumerable.Range(0, MatchPlaces.SideCount), (item, side) => WriteSide(view, item, side));
        state.AddList("attackers", view.Attackers.ToArray(), (item, card) => item.Add("card", card));
        state.AddList("blocks", view.Blocks.ToArray(), (item, block) =>
        {
            item.Add("blocker", block.Blocker);
            item.Add("attacker", block.Attacker);
        });
    }

    private static void WriteSide(MatchView view, GameState state, int side)
    {
        MatchPlaces places = view.Places;
        state.Add("life", view.GetLife(side));
        state.Add("deck", view.Cards.Count(places.GetDeck(side)));
        state.Add("graveyard", view.Cards.Count(places.GetGraveyard(side)));
        state.Add("readyShards", view.CountReadyShards(side));
        state.AddList("shards", Enumerable.Range(0, view.Cards.Count(places.GetShards(side))), (item, index) =>
        {
            MatchShard shard = view.GetShard(side, index);
            item.Add("group", shard.Group);
            item.Add("isSpent", shard.IsSpent);
        });
        state.AddList("hand", view.Cards.GetCards(places.GetHand(side)).ToArray(), (item, card) => WriteCard(view, item, card));
        int?[] onTable = [.. Enumerable.Range(0, places.RowCount).SelectMany(row => view.Cards.GetCards(places.GetRow(side, row)).ToArray())];
        state.AddList("table", onTable, (item, card) => WriteFighter(view, item, card!.Value));
    }

    private static void WriteCard(MatchView view, GameState state, int? number)
    {
        if (number is not int seen || view.GetCard(seen) is not MatchCard card)
        {
            state.Add("isHidden", true);
            return;
        }

        state.Add("card", seen);
        state.Add("name", card.Printed.Name);
        state.Add("cost", card.Cost);
    }

    private static void WriteFighter(MatchView view, GameState state, int number)
    {
        MatchCard card = view.GetCard(number)!.Value;
        state.Add("card", number);
        state.Add("name", card.Printed.Name);
        state.Add("isExhausted", card.IsExhausted);

        if (card.Printed.KindRules.Fights != true)
        {
            return;
        }

        state.Add("attack", card.Attack);
        state.Add("healthLeft", card.HealthLeft);
        state.Add("keywords", string.Join(", ", card.Keywords.ToList().Select(keyword => view.Catalog.Rules.FindName(keyword) ?? $"{keyword}")));
        state.Add("isFrozen", card.IsFrozen);
    }
}
