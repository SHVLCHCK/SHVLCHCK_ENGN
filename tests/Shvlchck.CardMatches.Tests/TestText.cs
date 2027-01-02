// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

/// <summary>Writes matches down, to compare them.</summary>
internal static class TestText
{
    /// <summary>Everything in a match, also what is hidden.</summary>
    public static string DescribeAll(CardMatch match)
    {
        MatchState state = match.State;
        StringBuilder text = new();
        _ = text.AppendLine($"{state.Phase} {state.Turn} {state.ActiveSide} {state.Chooser} {state.End} {state.Winner} {state.NextSerial}");
        _ = text.AppendLine(string.Join(',', state.Attackers.ToArray())).AppendLine(string.Join(',', state.Blocks.ToArray()));

        foreach (SideState side in state.Sides)
        {
            _ = text.AppendLine(
                $"{side.Life} {side.HandsPutBack} {side.ShardsPut} {side.CardsPlayed} {side.ExtraShards} {side.LockedShards} {side.HasAttacked}");
        }

        for (int place = 0; place < state.Places.All.Count; place++)
        {
            foreach (int card in state.Table.GetCards(place))
            {
                CardState at = state.Cards[card];
                _ = text.AppendLine(
                    $"{place} {card} {at.Printed} {at.Serial} {at.Home} {at.Damage} {at.EnteredTurn} {at.Marks} {at.AddedAttack} {state.Table.GetSight(card)}");
            }
        }

        return text.ToString();
    }

    /// <summary>Everything that a view says, apart from the events.</summary>
    public static string Describe(MatchView view)
    {
        GameState report = new();
        view.ReportState(report);
        StringBuilder text = new(report.ToJson());

        for (int place = 0; place < view.Places.All.Count; place++)
        {
            _ = text.AppendLine().Append($"{place}: ");

            foreach (int? card in view.Cards.GetCards(place))
            {
                _ = text.Append($"{card?.ToString() ?? "?"} {(card is int seen ? view.GetCard(seen) : null)}; ");
            }
        }

        for (int side = 0; side < 2; side++)
        {
            for (int index = 0; index < view.Cards.Count(view.Places.GetShards(side)); index++)
            {
                _ = text.AppendLine().Append($"{view.GetShard(side, index)}");
            }
        }

        return text.ToString();
    }
}
