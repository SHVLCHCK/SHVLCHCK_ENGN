// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.CardMatches;

/// <summary>Finds mistakes in the rules that no schema can find.</summary>
internal static class CardRulesCheck
{
    private const string KindsPath = "kinds";
    private const string KeywordsPath = "keywords";

    public static IReadOnlyList<CardMistake> FindMistakes(CardRulesFile rules)
    {
        CardMistake[] wrongNames =
        [
            .. rules.Kinds.Keys.Where(name => !Regex.IsMatch(name, CardMistakes.NamePattern))
                .Select(name => CardMistakes.DescribeWrongName(KindsPath, name)),
        ];

        // A wrong name cannot be a part of a path, so the place of any other mistake could not be found.
        return wrongNames.Length > 0
            ? wrongNames
            : [.. FindWrongHand(rules), .. rules.Kinds.SelectMany(kind => FindMistakes(rules, kind.Key, kind.Value)), .. FindTwoNames(rules), .. FindWrongWorth(rules)];
    }

    private static IEnumerable<CardMistake> FindWrongHand(CardRulesFile rules)
    {
        if (rules.Kinds.Count == 0)
        {
            yield return new CardMistake(KindsPath, "There is no kind of card. Add at least one, such as 'creature'.");
        }

        if (rules.Hand.AfterPuttingBack is not null && (rules.Hand.TimesPutBack ?? 0) == 0)
        {
            yield return new CardMistake("hand.afterPuttingBack", "Nobody can put a hand back. Give 'timesPutBack', or leave this out.");
        }

        if (rules.Hand.Most < Math.Max(rules.Hand.AtStart, rules.Hand.AfterPuttingBack ?? 0))
        {
            yield return new CardMistake("hand.most", $"Only {rules.Hand.Most} cards fit into a hand, but it begins with more. Raise 'most'.");
        }
    }

    private static IEnumerable<CardMistake> FindMistakes(CardRulesFile rules, string name, CardKindRules kind)
    {
        string path = $"{KindsPath}.{name}";

        if (!kind.StaysOnTable)
        {
            foreach ((string value, bool isThere) in new[]
            {
                ("fights", kind.Fights == true), ("countsAs", kind.CountsAs is not null), ("most", kind.Most is not null), ("whenFull", kind.WhenFull is not null),
                ("cannotBeCopied", kind.CannotBeCopied == true),
            })
            {
                if (isThere)
                {
                    yield return new CardMistake($"{path}.{value}", $"'{value}' is only for cards that stay on the table. Leave it out, or set 'staysOnTable' to true.");
                }
            }

            yield break;
        }

        if (kind.DoesOldestLeave && kind.Most is null)
        {
            yield return new CardMistake($"{path}.whenFull", "Without 'most', there is always room. Give 'most', or leave this out.");
        }

        if (kind.CountsAs is string other && FindWrongParent(rules, name, kind, other) is string mistake)
        {
            yield return new CardMistake($"{path}.countsAs", mistake);
        }
    }

    private static string? FindWrongParent(CardRulesFile rules, string name, CardKindRules kind, string other)
    {
        return !rules.Kinds.TryGetValue(other, out CardKindRules? parent)
                ? $"There is no kind '{other}'. The kinds are {CardMistakes.ListNames(rules.Kinds.Keys)}."
            : other == name ? "A kind cannot count as itself. Leave it out."
            : parent.CountsAs is not null ? $"'{other}' counts as '{parent.CountsAs}' itself. Use '{parent.CountsAs}' here."
            : !parent.StaysOnTable ? $"'{other}' does not stay on the table, so nothing can lie among those cards."
            : (parent.Fights ?? false) != (kind.Fights ?? false) ? $"Only one of '{name}' and '{other}' fights. Give both the same 'fights'."
            : null;
    }

    private static IEnumerable<CardMistake> FindWrongWorth(CardRulesFile rules)
    {
        foreach (string name in (rules.Worth?.Keywords?.Keys ?? []).Where(name => rules.Keywords?.ContainsKey(name) != true))
        {
            yield return new CardMistake(
                "worth.keywords", $"There is no keyword '{name}'. The keywords are {CardMistakes.ListNames(rules.Keywords?.Keys ?? [])}.", name);
        }

        foreach (string name in (rules.Worth?.Kinds?.Keys ?? []).Where(name => rules.Kinds.GetValueOrDefault(name)?.Fights != true))
        {
            yield return new CardMistake(
                "worth.kinds",
                $"There is no kind '{name}' that fights. Those are {CardMistakes.ListNames(rules.Kinds.Where(kind => kind.Value.Fights == true).Select(kind => kind.Key))}.",
                name);
        }
    }

    private static IEnumerable<CardMistake> FindTwoNames(CardRulesFile rules)
    {
        Dictionary<CardKeyword, string> names = [];

        foreach ((string name, CardKeyword keyword) in rules.Keywords ?? new Dictionary<string, CardKeyword>())
        {
            if (!names.TryAdd(keyword, name))
            {
                yield return new CardMistake(KeywordsPath, $"'{names[keyword]}' and '{name}' are the same keyword. Keep one of them.", name);
            }
        }
    }
}
