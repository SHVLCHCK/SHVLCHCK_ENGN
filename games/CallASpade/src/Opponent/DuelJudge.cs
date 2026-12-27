// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.Games.CallASpade.Opponent;

/// <summary>What is important to a computer player.</summary>
/// <param name="Honey">What one honey is worth.</param>
/// <param name="ReachPercent">
/// How much of a treasure counts that one card could reach, in percent. 0 does not think about it at all.
/// </param>
/// <param name="Won">What it is worth to win.</param>
internal sealed record JudgeWeights(int Honey, int ReachPercent, int Won);

/// <summary>Says how good a situation is. It looks only at the table and the honey, and never at a hand or the deck.</summary>
internal sealed class DuelJudge
{
    private readonly JudgeWeights weights;

    /// <summary>The deepest that one card can dig.</summary>
    private readonly int deepestCard;

    public DuelJudge(DuelSetup setup, JudgeWeights weights)
    {
        this.weights = weights;
        deepestCard = setup.Cards.Max(card => card.NeedsDepth ? setup.Numbers.ClawMost : card.Number);
    }

    public Judgment Judge(Duel duel, Side side)
    {
        int honey = weights.Honey * (duel.GetHoney(side) - duel.GetHoney(side.GetOther()));

        return duel.Winner is Side winner
            ? new Judgment(honey, Reach: 0, winner == side ? weights.Won : -weights.Won)
            : new Judgment(honey, duel.Turn == side ? JudgeReach(duel) : -JudgeReach(duel), End: 0);
    }

    /// <summary>Counts what whoever plays next could take with one card.</summary>
    private int JudgeReach(Duel duel)
    {
        int honeyInReach = 0;

        for (int number = 0; number < Duel.HoleCount; number++)
        {
            Hole hole = duel.GetHole(number);

            if (duel.IsOpen(number) && hole.Left <= deepestCard)
            {
                honeyInReach += hole.Worth;
            }
        }

        return honeyInReach * weights.Honey * weights.ReachPercent / 100;
    }
}
