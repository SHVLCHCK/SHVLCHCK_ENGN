// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardCollections;

/// <summary>Says how good cards are for what they cost, with the numbers in <see cref="CardRulesFile.Worth"/>.</summary>
internal static class CardWorth
{
    private const double UsualForNumbers = 1;
    private const double UsualForAbility = 1.5;

    /// <summary>Compares each card with those of the same cost that fight as it does, or do not.</summary>
    /// <returns>A number for each card, from 0 for the worst one to 1 for the best one. A card without any to compare with gets a half.</returns>
    public static IReadOnlyDictionary<PrintedCard, double> Compare(CardCatalog catalog)
    {
        Dictionary<PrintedCard, double> compared = [];

        foreach (IGrouping<(int, bool), PrintedCard> group in catalog.Cards.GroupBy(card => (card.Cost, card.KindRules.Fights == true)))
        {
            Dictionary<PrintedCard, double> points = group.ToDictionary(card => card, card => Measure(card, catalog.Rules));
            (double least, double most) = (points.Values.Min(), points.Values.Max());

            foreach ((PrintedCard card, double number) in points)
            {
                compared.Add(card, most > least ? (number - least) / (most - least) : 0.5);
            }
        }

        return compared;
    }

    /// <summary>A card that does not fight can only be measured by how much it does.</summary>
    private static double Measure(PrintedCard card, CardRulesFile rules)
    {
        CardWorthRules worth = rules.Worth ?? new CardWorthRules();
        int effects = card.Abilities.Sum(CountEffects);

        if (card.KindRules.Fights != true)
        {
            return effects - card.LocksShards;
        }

        double keywords = (rules.Keywords ?? new Dictionary<string, CardKeyword>())
            .Where(keyword => card.Keywords.Contains(keyword.Value))
            .Sum(keyword => worth.Keywords?.GetValueOrDefault(keyword.Key) ?? 0);
        return (card.Attack * (worth.ForAttack ?? UsualForNumbers))
            + (card.Health * (worth.ForHealth ?? UsualForNumbers))
            + (effects * (worth.ForAbility ?? UsualForAbility))
            + keywords;
    }

    private static int CountEffects(CardAbility ability)
    {
        return ability switch
        {
            MomentAbility moment => moment.Effects.Count,
            UsedAbility used => used.Effects.Count,
            AlwaysAbility always => always.Effects.Count,
            _ => 1,
        };
    }
}
