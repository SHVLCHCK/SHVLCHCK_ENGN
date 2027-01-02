// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches.Tests;

/// <summary>
/// Powers for a few cards of the test game, so that random matches also have tokens, copies, cards that change sides and damage outside of a
/// fight. A game gets such powers from data later.
/// </summary>
internal sealed class WildPowers : IMatchPowers
{
    public void Notice(MatchTable table, MatchMoment moment, int card, int side)
    {
        MatchState state = table.State;

        if (moment == MatchMoment.TurnBegan)
        {
            foreach (int place in state.Table.GetCards(state.Places.GetRow(side, "place")))
            {
                Enqueue(table, moment, place, side);
            }
        }
        else if (card != MatchState.NoCard)
        {
            Enqueue(table, moment, card, side);
        }
    }

    public void Resolve(MatchTable table, in WaitingPower power)
    {
        MatchState state = table.State;
        int enemy = FindFirstCreature(state, 1 - power.Side);
        int own = FindFirstCreature(state, power.Side);

        switch (state.GetPrinted(power.Card).Name, (MatchMoment)power.Power)
        {
            case ("lantern", MatchMoment.Entered):
                _ = table.MakeToken(state.Catalog.Find("sprout")!, power.Side);
                break;
            case ("feast", MatchMoment.Used) when own >= 0:
                _ = table.MakeCopy(own, power.Side);
                break;
            case ("mouse", MatchMoment.Leaves) when enemy >= 0:
                _ = table.DealDamage(power.Card, enemy, 1);
                break;
            case ("sprout", MatchMoment.Leaves):
                table.HealPlayer(power.Side, 1);
                break;
            case ("shadow", MatchMoment.HitPlayer) when enemy >= 0:
                _ = table.TakeOver(enemy, power.Side);
                break;
            case ("loan", MatchMoment.Used) when enemy >= 0:
                table.ReturnToHand(enemy);
                break;
            case ("bridge", MatchMoment.TurnBegan):
                table.Draw(power.Side, 1);
                break;
            case ("fog", MatchMoment.Used) when state.Attackers.Length > 0:
                table.LeaveFight(state.Attackers[0]);
                break;
            case ("monk", MatchMoment.Blocks) when enemy >= 0:
                table.Freeze(enemy);
                break;
            case ("turtle", MatchMoment.Damaged):
                _ = table.DamagePlayer(power.Card, 1 - power.Side, 1, isInFight: false);
                break;
            default:
                break;
        }
    }

    private static void Enqueue(MatchTable table, MatchMoment moment, int card, int side)
    {
        table.Enqueue(new WaitingPower((int)moment, card, table.State.Cards[card].Serial, side, MatchState.NoCard, 0));
    }

    private static int FindFirstCreature(MatchState state, int side)
    {
        ReadOnlySpan<int> creatures = state.Table.GetCards(state.Places.GetRow(side, "creature"));
        return creatures.Length == 0 ? MatchState.NoCard : creatures[0];
    }
}
