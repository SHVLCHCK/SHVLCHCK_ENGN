// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Finds the best reaction to an attack.</summary>
internal sealed class ReactionPlanner(ReactionNumbers? numbers, AbilityJudge abilities)
{
    /// <summary>New blockers and strength for this turn help only when somebody can block an attack that matters.</summary>
    private const double ForHelpInFight = 1.5;
    private const double ForUselessHelp = -2;
    private const int StrongAttackPercent = 20;

    private readonly double above = numbers?.Above ?? 3.5;
    private readonly double forCost = numbers?.ForCost ?? 0.2;
    private readonly double inDanger = numbers?.InDanger ?? 8;

    public MatchChoice Choose(OwnSight sight)
    {
        MatchChoice best = MatchChoice.StopReacting();
        double mostPoints = above;
        int attack = sight.ReadAttackers().Sum(card => card.Attack);

        foreach (MatchChoice choice in sight.View.ListChoices().Where(choice => choice.Kind == MatchChoiceKind.Play))
        {
            double points = GetPoints(sight, sight.View.GetCard(choice.Card!.Value)!.Value, choice.Target, attack);

            if (points > mostPoints)
            {
                best = choice;
                mostPoints = points;
            }
        }

        return best;
    }

    private double GetPoints(OwnSight sight, in MatchCard card, MatchTarget? target, int attack)
    {
        bool canHelp = attack >= sight.GetPartOfLife(StrongAttackPercent) && sight.Allies.Any(ally => !ally.IsExhausted);
        int helping = card.Printed.Abilities.SelectMany(AbilityJudge.ListEffects).Count(HelpsInFight);
        return abilities.GetPointsWhenPlayed(sight, card, target)
            + (helping * (canHelp ? ForHelpInFight : ForUselessHelp))
            + (sight.Life <= attack ? inDanger : 0)
            + (card.Cost * forCost);
    }

    private static bool HelpsInFight(CardEffect effect)
    {
        return effect is MakeTokensEffect or StrengthenEffect { ThisTurn: true };
    }
}
