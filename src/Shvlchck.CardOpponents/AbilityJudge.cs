// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>One effect that could take place now, with everything that decides what it is worth.</summary>
/// <param name="Sight">What the side sees that would do it.</param>
/// <param name="Source">The card with the effect.</param>
/// <param name="Ability">The place of the ability on the card.</param>
/// <param name="Effect">The place of the effect in the ability.</param>
/// <param name="Target">The target that would be chosen, or null.</param>
internal readonly record struct PossibleEffect(OwnSight Sight, MatchCard Source, int Ability, int Effect, MatchTarget? Target)
{
    /// <summary>How often an amount counts.</summary>
    public int Count(AbilityCount? forEach)
    {
        return Sight.Judge.Count(forEach, Sight.Side);
    }

    /// <summary>How good a target is, by the rules with which the match itself chooses targets.</summary>
    public double GetPoints(MatchTarget target)
    {
        return Sight.Judge.GetPoints(Source.Number, Ability, Effect, target);
    }

    public bool IsEnemy(MatchTarget target)
    {
        return (target.Player ?? Sight.View.GetCard(target.Card!.Value)!.Value.Side) != Sight.Side;
    }
}

/// <summary>Says what an ability is worth if it takes place now. One point is about what one point of attack on the table is worth.</summary>
internal sealed class AbilityJudge(EffectNumbers? numbers)
{
    /// <summary>More than anything else can be worth. Losing the match is as bad.</summary>
    public const double WinsTheMatch = 100;

    private readonly LifeEffectJudge life = new(numbers);
    private readonly CardEffectJudge cards = new(numbers);
    private readonly PlayerEffectJudge players = new(numbers);

    /// <summary>What a card does at the moment in which it is played.</summary>
    public double GetPointsWhenPlayed(OwnSight sight, in MatchCard card, MatchTarget? target)
    {
        double points = 0;

        for (int number = 0; number < card.Printed.Abilities.Count; number++)
        {
            points += card.Printed.Abilities[number] is MomentAbility { When: AbilityMoment.Played } ? GetPoints(sight, card, number, target) : 0;
        }

        return points;
    }

    public double GetPoints(OwnSight sight, in MatchCard card, int number, MatchTarget? target)
    {
        CardAbility ability = card.Printed.Abilities[number];

        if (!sight.Judge.IsTrue(ability.If, sight.Side))
        {
            return 0;
        }

        IReadOnlyList<CardEffect> effects = ListEffects(ability);
        double points = 0;

        for (int index = 0; index < effects.Count; index++)
        {
            PossibleEffect possible = new(sight, card, number, index, target);
            points += life.GetPoints(possible, effects[index])
                ?? cards.GetPoints(possible, effects[index])
                ?? players.GetPoints(possible, effects[index]);
        }

        return points;
    }

    /// <summary>What an ability does once. One that always holds does nothing at any moment.</summary>
    public static IReadOnlyList<CardEffect> ListEffects(CardAbility ability)
    {
        return ability switch
        {
            MomentAbility moment => moment.Effects,
            UsedAbility used => used.Effects,
            _ => [],
        };
    }
}
