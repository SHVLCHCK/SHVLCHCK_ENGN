// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>
/// Chooses a target by rules, when no player does: for abilities that begin by themselves. It gives every target points and takes the one with
/// the most.
/// </summary>
/// <remarks>
/// What a card is worth comes from the rules of the game, because its keywords and kinds do too, and a game changes them while it is balanced.
/// What each effect makes of that is here, because it follows from what the effect does and is the same in every game.
/// </remarks>
internal sealed class TargetChooser(MatchState state)
{
    /// <summary>For a target that an effect would only help the other side with, or hurt the own one.</summary>
    private const double Never = -1000;
    private const double WinsTheMatch = 1000;

    private readonly CardWorthRules worth = state.Catalog.Rules.Worth ?? new CardWorthRules();

    /// <summary>Chooses one of the targets that are allowed. Of several with the same points, it is always the same one.</summary>
    /// <param name="effect">The first effect of the ability that has a chosen target.</param>
    /// <param name="source">The card with the ability.</param>
    /// <param name="side">The side for which it is chosen.</param>
    /// <param name="choices">The targets. At least one.</param>
    /// <returns>The target.</returns>
    public int Choose(PreparedEffect effect, in CardIdentity source, int side, ReadOnlySpan<int> choices)
    {
        int best = choices[0];
        double mostPoints = GetPoints(effect, source, side, best);

        foreach (int target in choices[1..])
        {
            double points = GetPoints(effect, source, side, target);

            if (points > mostPoints || (points == mostPoints && GetOrder(target) < GetOrder(best)))
            {
                best = target;
                mostPoints = points;
            }
        }

        return best;
    }

    /// <summary>What a card on the table is worth to its side.</summary>
    public double GetWorth(int card)
    {
        PrintedCard printed = state.GetPrinted(card);

        if (!state.IsFighter(card))
        {
            return worth.OtherCard + printed.Cost;
        }

        double points = (state.GetAttack(card) * worth.Attack) + (Math.Max(0, state.GetHealth(card)) * worth.Health);
        KeywordSet keywords = state.GetKeywords(card);

        // Always in the same order, because the last digits of a sum depend on it.
        for (CardKeyword keyword = 0; keyword <= CardKeyword.Shielded; keyword++)
        {
            points += keywords.Contains(keyword) ? state.Catalog.GetWorth(keyword) : 0;
        }

        points += printed.Abilities.Count * worth.Ability;
        return points + (worth.Kinds?.GetValueOrDefault(printed.Kind) ?? 0);
    }

    /// <summary>Players come first, the second one before the first one, and then the cards in the order in which they came into the match.</summary>
    private int GetOrder(int target)
    {
        return TargetNumber.IsPlayer(target) ? target : state.Cards[target].Serial;
    }

    /// <summary>How good a target is for a side. Below 0, the effect would do harm to this side.</summary>
    public double GetPoints(PreparedEffect effect, in CardIdentity source, int side, int target)
    {
        int times = AbilityCounts.Count(state, effect.ForEach, state.FindSide(source));

        if (TargetNumber.IsPlayer(target))
        {
            return GetPointsOfPlayer(effect, TargetNumber.GetPlayer(target), side, effect.Amount * times);
        }

        bool isEnemy = state.FindSide(target) != side;
        return effect.Action switch
        {
            EffectAction.Heal => isEnemy ? Never : Math.Min(effect.Amount * times, state.Cards[target].Damage) * 1.5,
            EffectAction.Strengthen => GetPointsOfStrength(target, isEnemy, effect.Amount * times, effect.Health * times),
            EffectAction.GiveKeyword => GetPointsOfStrength(target, isEnemy, attack: 0, health: 0),
            EffectAction.Copy => isEnemy ? Never : GetWorth(target),
            _ => isEnemy ? GetPointsOfHarm(effect, source, target, effect.Amount * times) : Never,
        };
    }

    private double GetPointsOfPlayer(PreparedEffect effect, int player, int side, int amount)
    {
        int life = state.Sides[player].Life;
        int lifeAtStart = state.Catalog.Rules.Life;

        if (effect.Action == EffectAction.Heal)
        {
            // Life far above that of the beginning helps little, and with half of it left, each one counts more.
            int useful = Math.Min(amount, Math.Max(0, (lifeAtStart * 3 / 2) - life));
            return player != side ? Never : useful * (life <= lifeAtStart / 2 ? 1.4 : 0.8);
        }

        return player == side ? Never
            : amount >= life ? WinsTheMatch
            : 2 + (amount * 1.2) + (life <= lifeAtStart * 2 / 5 ? 4 : 0);
    }

    private double GetPointsOfHarm(PreparedEffect effect, in CardIdentity source, int target, int amount)
    {
        double value = GetWorth(target);

        if (effect.Action is EffectAction.Destroy or EffectAction.Sacrifice)
        {
            return value + 1;
        }

        if (!state.IsFighter(target))
        {
            return Never;
        }

        ref CardState enemy = ref state.Cards[target];
        return effect.Action switch
        {
            EffectAction.Damage => WouldDestroy(source, target, amount) ? value + 3 : value * 0.25,
            EffectAction.TakeOver => value * 1.3,
            EffectAction.ReturnToHand => (enemy.Is(CardMarks.IsCopy) || state.GetPrinted(target).IsToken ? value * 1.4 : value * 0.55)
                + enemy.AddedAttack + enemy.AddedHealth,
            EffectAction.Exhaust or EffectAction.Freeze => enemy.Is(CardMarks.IsExhausted) ? 0 : value * 0.5,
            EffectAction.LeaveFight => (state.GetAttack(target) * 1.5) + 1,
            EffectAction.Fight => GetPointsOfFight(source, target, value),
            _ => value,
        };
    }

    private bool WouldDestroy(in CardIdentity source, int target, int amount)
    {
        int dealt = state.Has(target, CardKeyword.Armored) ? Math.Max(0, amount - 1) : amount;
        return dealt >= state.GetHealthLeft(target) || (dealt > 0 && state.GetKeywords(source).Contains(CardKeyword.Deadly));
    }

    private double GetPointsOfFight(in CardIdentity source, int target, double value)
    {
        if (!state.IsStill(source) || state.GetAttack(source.Number) < state.GetHealthLeft(target))
        {
            return -2;
        }

        return state.GetAttack(target) < state.GetHealthLeft(source.Number) ? value + 4 : value;
    }

    private double GetPointsOfStrength(int target, bool isEnemy, int attack, int health)
    {
        double value = GetWorth(target);

        if (attack < 0 || health < 0)
        {
            bool wouldDestroy = state.GetHealth(target) + health <= 0 || state.GetHealthLeft(target) + health <= 0;
            return !isEnemy ? Never : wouldDestroy ? value + 3 : value * 0.4;
        }

        if (isEnemy || !state.IsFighter(target))
        {
            return Never;
        }

        double points = (value * 0.3) + (state.Cards[target].Is(CardMarks.IsExhausted) ? 0 : 1);
        return points + (attack > 0 && state.GetAttack(target) > 0 ? 1 : 0);
    }
}
