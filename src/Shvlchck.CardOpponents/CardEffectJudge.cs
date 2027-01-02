// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Says what effects are worth that do something to cards on the table.</summary>
/// <remarks>
/// What a card is worth comes from the rules of the game, and so do the points of a target that somebody chooses. How the numbers go together
/// follows from what the effects do, so it is here. What a game can like more or less is in <see cref="EffectNumbers"/>.
/// </remarks>
internal sealed class CardEffectJudge(EffectNumbers? numbers)
{
    /// <summary>A bad target counts against an ability only so much, because it can do more than one thing.</summary>
    private const double WorstTarget = -2;

    /// <summary>In a group, somebody is always there for whom it does not matter.</summary>
    private const double PartOfGroup = 0.8;
    private const double PartOfChosen = 1.1;
    private const double ForChosen = 0.5;

    /// <summary>Strength for one turn helps the most before the own attack, and otherwise only for blocking.</summary>
    private const double PartBeforeAttack = 0.55;
    private const double PartAfterAttack = 0.4;

    private readonly double strengthen = numbers?.Strengthen ?? 1;
    private readonly double weaken = numbers?.Weaken ?? 0.7;
    private readonly double giveKeyword = numbers?.GiveKeyword ?? 1.2;
    private readonly double holdBack = numbers?.HoldBack ?? 0.35;
    private readonly double leaveFight = numbers?.LeaveFight ?? 0.8;

    /// <summary>Gives the points, or null for an effect that does nothing to cards on the table.</summary>
    public double? GetPoints(in PossibleEffect possible, CardEffect effect)
    {
        return effect switch
        {
            StrengthenEffect change => GetPointsOfStrength(possible, change),
            GiveKeywordEffect given => HelpsEnemy(possible, EffectReach.ToEffectTarget(given.Target)) ? -giveKeyword : giveKeyword,
            LeaveFightEffect => possible.Target?.Card is int attacker ? GetPointsOfLeaving(possible.Sight, attacker) : 0,
            CopyEffect copy => GetPointsOfCopy(possible, EffectReach.ToEffectTarget(copy.Target)),
            SacrificeEffect { Target: CardTarget.RandomOtherAlly } => GetPointsOfOffering(possible),
            CardsEffect other => GetPointsOfHarm(possible, other),
            _ => null,
        };
    }

    private double GetPointsOfHarm(in PossibleEffect possible, CardsEffect effect)
    {
        EffectTarget target = EffectReach.ToEffectTarget(effect.Target);

        if (EffectReach.IsChosen(target))
        {
            return possible.Target is MatchTarget chosen ? Math.Max(WorstTarget, possible.GetPoints(chosen)) : 0;
        }

        // For a card that comes back or stays, only the time is lost.
        double part = effect is DestroyEffect or SacrificeEffect or TakeOverEffect or FightEffect ? 1 : holdBack;
        MatchJudge judge = possible.Sight.Judge;
        return EffectReach.WeighHarm(possible, target, card => judge.GetWorth(card.Number) * part);
    }

    private double GetPointsOfStrength(in PossibleEffect possible, StrengthenEffect effect)
    {
        int times = possible.Count(effect.ForEach);
        int attack = (effect.Attack ?? 0) * times;
        int health = (effect.Health ?? 0) * times;
        EffectTarget target = EffectReach.ToEffectTarget(effect.Target);

        if (attack < 0 || health < 0)
        {
            MatchJudge judge = possible.Sight.Judge;
            return EffectReach.IsChosen(target)
                ? possible.Target is MatchTarget chosen ? possible.GetPoints(chosen) : 0
                : EffectReach.WeighHarm(
                    possible, target, card => card.HealthLeft + health <= 0 ? judge.GetWorth(card.Number) : -(attack + health) * weaken);
        }

        double points = (effect.ThisTurn != true ? 1 : possible.Sight.CanStillAttack ? PartBeforeAttack : PartAfterAttack) * strengthen * (attack + health);
        return target == EffectTarget.ThisCard ? points
            : !EffectReach.IsChosen(target) ? -EffectReach.WeighHarm(possible, target, _ => points * PartOfGroup)
            : possible.Target is null ? 0
            : ((points * PartOfChosen) + ForChosen) * (HelpsEnemy(possible, target) ? -1 : 1);
    }

    /// <summary>Says whether something good would reach only the other side.</summary>
    private static bool HelpsEnemy(in PossibleEffect possible, EffectTarget target)
    {
        return target is EffectTarget.AllEnemies or EffectTarget.RandomEnemy
            || (EffectReach.IsChosen(target) && possible.Target is MatchTarget chosen && possible.IsEnemy(chosen));
    }

    /// <summary>It is worth the damage that it stops, and a little of the card, which cannot destroy anybody now.</summary>
    private double GetPointsOfLeaving(OwnSight sight, int attacker)
    {
        const double PartOfWorth = 0.3;
        int damage = Math.Min(sight.View.GetCard(attacker)!.Value.Attack, sight.Life);
        return (damage * leaveFight) + (sight.Judge.GetWorth(attacker) * PartOfWorth);
    }

    private static double GetPointsOfCopy(in PossibleEffect possible, EffectTarget target)
    {
        MatchJudge judge = possible.Sight.Judge;

        if (EffectReach.IsChosen(target))
        {
            return possible.Target?.Card is int card ? judge.GetWorth(card) : 0;
        }

        // A copy of a card of the other side is as good as one of an own card.
        int side = possible.Sight.Side;
        return EffectReach.WeighHarm(possible, target, copied => judge.GetWorth(copied.Number) * (copied.Side == side ? -1 : 1));
    }

    /// <summary>Chance takes the card, but somebody who pays like this does it when there is one that matters little.</summary>
    private static double GetPointsOfOffering(in PossibleEffect possible)
    {
        int source = possible.Source.Number;
        MatchJudge judge = possible.Sight.Judge;
        return -possible.Sight.Allies.Where(card => card.Number != source).Select(card => judge.GetWorth(card.Number)).DefaultIfEmpty(0).Min();
    }
}
