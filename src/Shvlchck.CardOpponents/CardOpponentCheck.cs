// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardOpponents;

/// <summary>Finds mistakes in the file of an opponent that no schema can find, together with the rules of the game.</summary>
internal static class CardOpponentCheck
{
    /// <summary>A mistake, and the names that lead to it in the file. A wrong name is beside them, because it may not fit into a path.</summary>
    private readonly record struct Mistake(string Path, string Message, string? WrongName = null);

    /// <exception cref="ShvlchckException">Thrown with every mistake in a line of its own.</exception>
    public static void ThrowIfWrong(CardOpponentFile file, CardRulesFile rules, string fileName, byte[] contents)
    {
        Mistake[] mistakes = [.. FindUseless(file, rules), .. FindWrongOrder(file), .. FindWrongKinds(file, rules)];

        if (mistakes.Length > 0)
        {
            throw new ShvlchckException(
                CardOpponentErrorCodes.WrongOpponent,
                string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {FindPlace(contents, mistake)}: {mistake.Message}")));
        }
    }

    /// <summary>A part for something that the game does not have would only make somebody believe that it does.</summary>
    private static IEnumerable<Mistake> FindUseless(CardOpponentFile file, CardRulesFile rules)
    {
        if (file.Shards is not null && rules.Shards is null)
        {
            yield return new Mistake("shards", "The rules have no shards, so the opponent needs no numbers for them. Remove 'shards'.");
        }

        if (file.Fights is not null && rules.Kinds.Values.All(kind => kind.Fights != true))
        {
            yield return new Mistake("fights", "No kind in the rules fights, so the opponent needs no numbers for it. Remove 'fights'.");
        }

        if (file.Reactions is not null && rules.Kinds.Values.All(kind => kind.IsReaction != true))
        {
            yield return new Mistake("reactions", "No kind in the rules is a reaction, so the opponent needs no numbers for it. Remove 'reactions'.");
        }
    }

    private static IEnumerable<Mistake> FindWrongOrder(CardOpponentFile file)
    {
        if (file.FirstHand is { CheapCost: int cheap, ExpensiveCost: int expensive } && expensive <= cheap)
        {
            yield return new Mistake(
                "firstHand.expensiveCost",
                $"A card that costs {cheap} would be cheap and expensive at once. Make 'expensiveCost' higher than 'cheapCost'.");
        }

        if (file.Shards is { AlwaysBelow: int always, MostlyBelow: int mostly } && mostly < always)
        {
            yield return new Mistake(
                "shards.mostlyBelow",
                $"With fewer than {always} shards, the opponent always wants one more, so {mostly} says nothing. Make 'mostlyBelow' at least as high "
                    + "as 'alwaysBelow'.");
        }
    }

    private static IEnumerable<Mistake> FindWrongKinds(CardOpponentFile file, CardRulesFile rules)
    {
        foreach (string name in (file.Shards?.Cards?.Kinds?.Keys ?? []).Where(name => !rules.Kinds.ContainsKey(name)))
        {
            yield return DescribeUnknownKind("shards.cards.kinds", name, rules);
        }

        const string PlaysPath = "plays.kinds";

        foreach ((string name, PlayKindNumbers numbers) in file.Plays?.Kinds ?? new Dictionary<string, PlayKindNumbers>())
        {
            if (!rules.Kinds.TryGetValue(name, out CardKindRules? kind))
            {
                yield return DescribeUnknownKind(PlaysPath, name, rules);
            }
            else if (kind.IsReaction == true)
            {
                yield return new Mistake(
                    PlaysPath, $"A card of the kind '{name}' is never played in the own turn. Its numbers are in 'reactions'. Remove it here.", name);
            }
            else if (kind.Fights != true && (numbers.ForAttack ?? numbers.ForHealth) is not null)
            {
                yield return new Mistake(
                    PlaysPath, $"A card of the kind '{name}' does not fight, so it has no attack and no health. Remove 'forAttack' and 'forHealth'.", name);
            }
            else if (!kind.StaysOnTable && (numbers.ForReplacing ?? numbers.ForReplacingBetter) is not null)
            {
                yield return new Mistake(
                    PlaysPath,
                    $"A card of the kind '{name}' is used up, so no other one leaves the table for it. Remove 'forReplacing' and 'forReplacingBetter'.",
                    name);
            }
        }
    }

    private static Mistake DescribeUnknownKind(string path, string name, CardRulesFile rules)
    {
        string kinds = string.Join(", ", rules.Kinds.Keys.Select(kind => $"'{kind}'"));
        return new Mistake(path, $"There is no kind '{name}' in the rules. The kinds are {kinds}.", name);
    }

    private static FilePlace FindPlace(byte[] contents, Mistake mistake)
    {
        return mistake.WrongName is string name
            ? JsonPlaceFinder.FindName(contents, mistake.Path, name)
            : JsonPlaceFinder.FindValue(contents, mistake.Path);
    }
}
