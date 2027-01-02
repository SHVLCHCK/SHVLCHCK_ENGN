// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardOpponents;

/// <summary>Adds up what an effect does to all cards that it reaches without a choice.</summary>
internal static class EffectReach
{
    /// <summary>
    /// Weighs harm to cards. It is good for the other side's cards and bad for the own ones. For something that helps cards, turn the sign around.
    /// </summary>
    /// <param name="possible">The effect.</param>
    /// <param name="target">Which cards it reaches.</param>
    /// <param name="getHarm">How much harm it does to one of them.</param>
    /// <returns>The points. When chance takes one of several cards, it is what comes out on average.</returns>
    public static double WeighHarm(in PossibleEffect possible, EffectTarget target, Func<MatchCard, double> getHarm)
    {
        int source = possible.Source.Number;
        IReadOnlyList<MatchCard> enemies = possible.Sight.Enemies;
        IReadOnlyList<MatchCard> allies = possible.Sight.Allies;
        IEnumerable<MatchCard> others = allies.Where(card => card.Number != source);
        return target switch
        {
            EffectTarget.AllEnemies => enemies.Sum(getHarm),
            EffectTarget.AllAllies => -allies.Sum(getHarm),
            EffectTarget.OtherAllies => -others.Sum(getHarm),
            EffectTarget.AllCards => enemies.Sum(getHarm) - allies.Sum(getHarm),
            EffectTarget.AllOthers => enemies.Sum(getHarm) - others.Sum(getHarm),
            EffectTarget.RandomEnemy => enemies.Select(getHarm).DefaultIfEmpty(0).Average(),
            EffectTarget.RandomOtherAlly => -others.Select(getHarm).DefaultIfEmpty(0).Average(),
            EffectTarget.ThisCard => -allies.Where(card => card.Number == source).Sum(getHarm),
            _ => 0,
        };
    }

    /// <summary>The same targets have the same names for effects that reach only cards. A chosen one is the same card for all of them.</summary>
    public static EffectTarget ToEffectTarget(CardTarget target)
    {
        return target switch
        {
            CardTarget.ThisCard => EffectTarget.ThisCard,
            CardTarget.Newcomer => EffectTarget.Newcomer,
            CardTarget.AllAllies => EffectTarget.AllAllies,
            CardTarget.OtherAllies => EffectTarget.OtherAllies,
            CardTarget.AllEnemies => EffectTarget.AllEnemies,
            CardTarget.AllOthers => EffectTarget.AllOthers,
            CardTarget.AllCards => EffectTarget.AllCards,
            CardTarget.RandomEnemy => EffectTarget.RandomEnemy,
            CardTarget.RandomOtherAlly => EffectTarget.RandomOtherAlly,
            _ => EffectTarget.ChosenCard,
        };
    }

    public static bool IsChosen(EffectTarget target)
    {
        return target >= EffectTarget.ChosenAnybody;
    }
}
