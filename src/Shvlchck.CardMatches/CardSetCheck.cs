// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.CardMatches;

/// <summary>Finds mistakes in cards that no schema can find, together with the rules.</summary>
internal static class CardSetCheck
{
    private const string CardsPath = "cards";

    /// <param name="set">The cards.</param>
    /// <param name="rules">The rules, without mistakes.</param>
    /// <param name="earlier">The files that were checked before.</param>
    /// <param name="all">All files, because an ability can make a token of any of them.</param>
    public static IReadOnlyList<CardMistake> FindMistakes(
        CardSetFile set, CardRulesFile rules, IReadOnlyList<CardSetFile> earlier, IReadOnlyList<CardSetFile> all)
    {
        CardMistake[] wrongNames =
        [
            .. set.Cards.Keys.Where(name => !Regex.IsMatch(name, CardMistakes.NamePattern))
                .Select(name => CardMistakes.DescribeWrongName(CardsPath, name)),
            .. set.Cards.Keys.Where(name => earlier.Any(other => other.Cards.ContainsKey(name)))
                .Select(name => new CardMistake(CardsPath, $"Another file has a card '{name}' already. Give one of them another name.", name)),
        ];

        if (wrongNames.Length > 0)
        {
            return wrongNames;
        }

        CardAbilityCheck abilities = new(rules, name => all.Select(file => file.Cards.GetValueOrDefault(name)).FirstOrDefault(card => card is not null));
        return
        [
            .. set.Cards.SelectMany(card => FindMistakes(card.Value, rules, $"{CardsPath}.{card.Key}")
                .Concat(abilities.FindMistakes(card.Value, $"{CardsPath}.{card.Key}"))),
        ];
    }

    private static IEnumerable<CardMistake> FindMistakes(CardEntry card, CardRulesFile rules, string path)
    {
        if (!rules.Kinds.TryGetValue(card.Kind, out CardKindRules? kind))
        {
            yield return new CardMistake(
                $"{path}.kind", $"There is no kind '{card.Kind}'. The kinds in the rules are {CardMistakes.ListNames(rules.Kinds.Keys)}.");
            yield break;
        }

        foreach (CardMistake mistake in FindMistakesOfFight(card, kind, path).Concat(FindMistakesOfCost(card, rules, path)))
        {
            yield return mistake;
        }

        if (card.IsToken == true && !kind.StaysOnTable)
        {
            yield return new CardMistake($"{path}.isToken", $"A token has to stay on the table, and a '{card.Kind}' does not. Use another kind.");
        }

        for (int index = 0; index < (card.Keywords?.Count ?? 0); index++)
        {
            string name = card.Keywords![index];

            if (rules.Keywords?.ContainsKey(name) != true)
            {
                yield return new CardMistake(
                    $"{path}.keywords[{index}]",
                    $"There is no keyword '{name}'. The keywords in the rules are {CardMistakes.ListNames(rules.Keywords?.Keys ?? [])}.");
            }
            else if (card.Keywords.Take(index).Contains(name))
            {
                yield return new CardMistake($"{path}.keywords[{index}]", $"The keyword '{name}' is there twice. Remove one of them.");
            }
        }
    }

    private static IEnumerable<CardMistake> FindMistakesOfFight(CardEntry card, CardKindRules kind, string path)
    {
        bool fights = kind.Fights ?? false;

        if (fights && (card.Attack is null || card.Health is null))
        {
            yield return new CardMistake(path, $"A '{card.Kind}' fights, so it needs 'attack' and 'health'.");
        }

        foreach ((string value, bool isThere) in new[]
        {
            ("attack", card.Attack is not null), ("health", card.Health is not null), ("keywords", card.Keywords is not null),
        })
        {
            if (!fights && isThere)
            {
                yield return new CardMistake($"{path}.{value}", $"A '{card.Kind}' does not fight, so it cannot have '{value}'. Leave it out.");
            }
        }
    }

    private static IEnumerable<CardMistake> FindMistakesOfCost(CardEntry card, CardRulesFile rules, string path)
    {
        if (rules.Shards is null && card.Cost > 0)
        {
            yield return new CardMistake($"{path}.cost", "The rules have no 'shards', so nobody could pay for it. Leave 'cost' out, or add 'shards' to the rules.");
        }

        if (rules.Shards is null && card.LocksShards is not null)
        {
            yield return new CardMistake($"{path}.locksShards", "The rules have no 'shards'. Leave it out.");
        }

        if (card.Cost > rules.Shards?.Most)
        {
            yield return new CardMistake($"{path}.cost", $"It costs {card.Cost}, but nobody can have more than {rules.Shards.Most} shards. Lower it.");
        }
    }
}
