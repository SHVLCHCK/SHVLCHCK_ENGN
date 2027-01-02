// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Finds the best card to play or ability to use in a turn.</summary>
internal sealed class PlayPlanner(PlayNumbers? numbers, AbilityJudge abilities)
{
    private static readonly PlayKindNumbers UsualForFighters = new()
    {
        Points = 5,
        ForCost = 0.15,
        ForAttack = 0.8,
        ForHealth = 0.6,
        ForKeyword = 0.75,
        ForAbility = 0.75,
        ForPlayed = 0.6,
        ForReplacing = 4,
    };

    private static readonly PlayKindNumbers UsualForOthersOnTable = new() { Points = 4.2, ForCost = 0.4, ForAbility = 0.8, ForPlayed = 1, ForReplacing = 5 };

    private static readonly PlayKindNumbers UsualForUsedUp = new() { Points = 0, ForCost = 0.25, ForAbility = 0, ForPlayed = 1 };

    private readonly double above = numbers?.Above ?? 3;
    private readonly double forShard = numbers?.ForShard ?? 0.8;
    private readonly double forExhausting = numbers?.ForExhausting ?? 0.5;

    /// <summary>Gives the best play, or null when none is good enough.</summary>
    public MatchChoice? Choose(OwnSight sight)
    {
        MatchChoice? best = null;
        double mostPoints = above;
        int bestSerial = 0;

        foreach (MatchChoice choice in sight.View.ListChoices().Where(choice => choice.Kind is MatchChoiceKind.Play or MatchChoiceKind.UseAbility))
        {
            MatchCard card = sight.View.GetCard(choice.Card!.Value)!.Value;
            double points = choice.Kind == MatchChoiceKind.Play ? GetPointsOfCard(sight, card, choice.Target) : GetPointsOfUse(sight, card, choice);

            // Of two that are equally good, it is the older card. So the same situation always leads to the same choice.
            if (points > mostPoints || (points == mostPoints && best is not null && card.Serial < bestSerial))
            {
                best = choice;
                mostPoints = points;
                bestSerial = card.Serial;
            }
        }

        return best;
    }

    private double GetPointsOfUse(OwnSight sight, in MatchCard card, MatchChoice choice)
    {
        UsedAbility ability = (UsedAbility)card.Printed.Abilities[choice.Ability!.Value];
        return abilities.GetPoints(sight, card, choice.Ability.Value, choice.Target)
            - ((ability.Shards ?? 0) * forShard)
            - (ability.Exhausts == true && card.Printed.KindRules.Fights == true ? forExhausting : 0);
    }

    private double GetPointsOfCard(OwnSight sight, in MatchCard card, MatchTarget? target)
    {
        PrintedCard printed = card.Printed;
        PlayKindNumbers? own = numbers?.Kinds?.GetValueOrDefault(printed.Kind);
        PlayKindNumbers usual = printed.KindRules.Fights == true ? UsualForFighters
            : printed.KindRules.StaysOnTable ? UsualForOthersOnTable
            : UsualForUsedUp;
        double Get(Func<PlayKindNumbers, double?> read)
        {
            return (own is null ? null : read(own)) ?? read(usual) ?? 0;
        }

        double printedPoints = (printed.Attack * Get(kind => kind.ForAttack))
            + (printed.Health * Get(kind => kind.ForHealth))
            + (printed.Keywords.Count * Get(kind => kind.ForKeyword))
            + (printed.Abilities.Count * Get(kind => kind.ForAbility));
        double points = Get(kind => kind.Points) + printedPoints + (card.Cost * Get(kind => kind.ForCost));

        if (sight.Judge.FindLeaving(printed, sight.Side) is int leaving)
        {
            bool isBetter = sight.View.GetCard(leaving)!.Value.Printed.Cost >= printed.Cost;
            points -= isBetter ? Get(kind => kind.ForReplacingBetter ?? kind.ForReplacing) : Get(kind => kind.ForReplacing);
        }

        return points + (abilities.GetPointsWhenPlayed(sight, card, target) * Get(kind => kind.ForPlayed));
    }
}
