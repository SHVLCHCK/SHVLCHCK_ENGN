// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Says what damage and healing are worth, for players and for cards.</summary>
internal sealed class LifeEffectJudge(EffectNumbers? numbers)
{
    /// <summary>A bad target counts against an ability only so much, because it can do more than one thing.</summary>
    private const double WorstTarget = -3;

    /// <summary>A card that is gone is a little better than its worth, because it can do nothing any more.</summary>
    private const double ForDestroying = 1;
    private const double ForOwnLife = 0.5;

    /// <summary>With less than this part of the life at the start, each one counts. More than the second part is of no use.</summary>
    private const int LittleLifePercent = 70;
    private const int UsefulLifePercent = 125;
    private const double ForLifeInPlenty = 0.1;
    private const double ForHealingGroup = 0.8;
    private const double ForHealingChosen = 1.2;

    private readonly double damage = numbers?.Damage ?? 0.9;
    private readonly double damageByChance = numbers?.DamageByChance ?? 0.8;
    private readonly double hurt = numbers?.Hurt ?? 0.3;
    private readonly double heal = numbers?.Heal ?? 0.6;

    /// <summary>Gives the points, or null for an effect that is neither damage nor healing.</summary>
    public double? GetPoints(in PossibleEffect possible, CardEffect effect)
    {
        return effect switch
        {
            DamageEffect hit => GetPointsOfDamage(possible, hit.Target, hit.Amount * possible.Count(hit.ForEach), hit.HealsYou == true),
            HealEffect help => GetPointsOfHealing(possible, help.Target, help.Amount * possible.Count(help.ForEach)),
            _ => null,
        };
    }

    private double GetPointsOfDamage(in PossibleEffect possible, EffectTarget target, int amount, bool healsYou)
    {
        OwnSight sight = possible.Sight;

        if (EffectReach.IsChosen(target))
        {
            return possible.Target is MatchTarget chosen
                ? Math.Max(WorstTarget, possible.GetPoints(chosen) * damage) + (healsYou ? amount * ForOwnLife : 0)
                : 0;
        }

        return target switch
        {
            EffectTarget.OtherPlayer => amount >= sight.OtherLife ? AbilityJudge.WinsTheMatch : amount * damage,
            EffectTarget.You => amount >= sight.Life ? -AbilityJudge.WinsTheMatch : -amount * damage,
            EffectTarget.RandomEnemy => sight.Enemies.Count > 0 ? amount * damageByChance : 0,
            _ => EffectReach.WeighHarm(
                possible, target, card => amount >= card.HealthLeft ? sight.Judge.GetWorth(card.Number) + ForDestroying : amount * hurt),
        };
    }

    private double GetPointsOfHealing(in PossibleEffect possible, EffectTarget target, int amount)
    {
        OwnSight sight = possible.Sight;

        if (!EffectReach.IsChosen(target))
        {
            return target switch
            {
                EffectTarget.You => GetPointsOfLife(sight, sight.Life, amount),
                EffectTarget.OtherPlayer => -GetPointsOfLife(sight, sight.OtherLife, amount),
                _ => -EffectReach.WeighHarm(possible, target, card => Math.Min(amount, card.Damage) * ForHealingGroup),
            };
        }

        if (possible.Target is not MatchTarget chosen)
        {
            return 0;
        }

        double points = chosen.Card is int healed
            ? Math.Min(amount, sight.View.GetCard(healed)!.Value.Damage) * ForHealingChosen
            : GetPointsOfLife(sight, sight.View.GetLife(chosen.Player!.Value), amount);
        return possible.IsEnemy(chosen) ? -points : points;
    }

    private double GetPointsOfLife(OwnSight sight, int life, int amount)
    {
        return life <= sight.GetPartOfLife(LittleLifePercent)
            ? Math.Min(amount, sight.GetPartOfLife(UsefulLifePercent) - life) * heal
            : amount * ForLifeInPlenty;
    }
}
