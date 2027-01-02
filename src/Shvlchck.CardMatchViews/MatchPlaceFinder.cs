// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Graphics;

namespace Shvlchck.CardMatchViews;

/// <summary>Finds where the things of a match are in the picture at this moment.</summary>
internal sealed class MatchPlaceFinder(ShownMatch shown, CardMovement movement, CardActs acts, CardStandIns standIns, IMatchTable table)
{
    private MatchView View => shown.View;

    /// <summary>Finds the place of an effect, or null when there is no such place for this event.</summary>
    /// <param name="place">Which place.</param>
    /// <param name="happened">What happened.</param>
    /// <param name="shard">Which shard of the side, or null for the newest.</param>
    public Vector3? Find(MatchEffectPlace place, in MatchEvent happened, int? shard)
    {
        return place switch
        {
            MatchEffectPlace.Card => FindCard(happened.Card, happened.Printed),
            MatchEffectPlace.Other => FindCard(happened.Other, happened.OtherPrinted),
            MatchEffectPlace.Target => happened.Target is MatchTarget target ? FindTarget(target) : null,
            MatchEffectPlace.Player => FindPlayer(happened.Side),
            MatchEffectPlace.OtherPlayer => FindPlayer(1 - happened.Side),
            MatchEffectPlace.Deck => happened.Side is int side ? table.FindPile(View.Places.GetDeck(side)) : null,
            MatchEffectPlace.Hand => happened.Side is int side ? table.FindPile(View.Places.GetHand(side)) : null,
            MatchEffectPlace.Graveyard => happened.Side is int side ? table.FindPile(View.Places.GetGraveyard(side)) : null,
            MatchEffectPlace.Shard => happened.Side is int side ? FindShard(side, shard) : null,
            _ => table.FindMiddle(),
        };
    }

    public Vector3 FindMiddle()
    {
        return table.FindMiddle();
    }

    public Vector3? FindPlayer(int? side)
    {
        return side is int known ? table.FindPlayer(known) : null;
    }

    public Vector3? FindCard(int card)
    {
        if (standIns.Find(card) is CardStandIn standIn)
        {
            return standIn.Position;
        }

        // A card that is used up works from the middle of the table, and not from the graveyard, where it is already.
        bool isUsedUp = View.GetCard(card) is MatchCard known && !known.Printed.KindRules.StaysOnTable && known.Place == View.Places.GetGraveyard(known.Home);
        return isUsedUp ? table.FindMiddle() : FindPose(card)?.Position;
    }

    /// <summary>Finds where a card lies with what it does now, such as attacking.</summary>
    public Pose? FindPose(int card)
    {
        return movement.Find(card) is ShownCard found ? acts.Change(card, found.Pose, blend: 1f) : null;
    }

    private Vector3? FindCard(int? card, PrintedCard? printed)
    {
        if (card is int number && FindCard(number) is Vector3 place)
        {
            return place;
        }

        return printed?.KindRules.StaysOnTable == false ? table.FindMiddle() : null;
    }

    private Vector3? FindTarget(in MatchTarget target)
    {
        return FindPlayer(target.Player) ?? (target.Card is int card ? FindCard(card) : null);
    }

    private Vector3 FindShard(int side, int? shard)
    {
        return table.FindShard(side, shard ?? Math.Max(0, View.Cards.Count(View.Places.GetShards(side)) - 1));
    }
}
