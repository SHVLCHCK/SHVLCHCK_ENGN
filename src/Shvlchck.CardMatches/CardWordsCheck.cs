// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Finds mistakes in the words themselves. <see cref="CardTextWriter"/> finds those that are missing.</summary>
internal sealed class CardWordsCheck(CardWordsFile words, CardCatalog catalog)
{
    private const string Effects = "effects";

    private readonly List<CardMistake> mistakes = [];

    public IReadOnlyList<CardMistake> FindMistakes()
    {
        CheckJoins();
        CheckMoments();
        CheckConditions();
        CheckEffects();
        CheckTargets();
        CheckKinds();
        CheckNames();
        return mistakes;
    }

    private void CheckJoins()
    {
        Check("joins.list", words.Joins.List, "first", "second");
        Check("joins.then", words.Joins.Then, "first", "second");
        Check("joins.and", words.Joins.And, "first", "second");
        Check("joins.sentence", words.Joins.Sentence, "text");
    }

    private void CheckMoments()
    {
        CheckCounted("locksShards", words.LocksShards, EffectPhrase.Amount);
        CheckTwice("moments", words.Moments, moment => moment.When);

        for (int number = 0; number < (words.Moments?.Count ?? 0); number++)
        {
            Check($"moments[{number}].text", words.Moments![number].Text, Effects);
        }

        if (words.Price is PriceWords price)
        {
            Check("price.text", price.Text, "price", Effects);
            CheckCounted("price.shards", price.Shards, EffectPhrase.Amount);
            Check("price.exhausts", price.Exhausts);
            Check("price.oncePerTurn", price.OncePerTurn);
        }
    }

    private void CheckConditions()
    {
        Check("turns.own", words.Turns?.Own, Effects);
        Check("turns.other", words.Turns?.Other, Effects);
        CheckTwice("counts", words.Counts, count => count.Count);

        for (int number = 0; number < (words.Counts?.Count ?? 0); number++)
        {
            CountWords count = words.Counts![number];
            CheckCounted($"counts[{number}].atLeast", count.AtLeast, EffectPhrase.Amount, Effects);
            CheckCounted($"counts[{number}].atMost", count.AtMost, EffectPhrase.Amount, Effects);
            Check($"counts[{number}].between", count.Between, "least", "most", Effects);
            Check($"counts[{number}].forEach", count.ForEach, "effect");
        }
    }

    private void CheckEffects()
    {
        foreach (EffectPhrase phrase in EffectPhrase.All)
        {
            CheckCounted($"effects.{phrase.Name}", words.Effects is null ? null : phrase.Find(words.Effects), [.. phrase.Values]);
        }
    }

    private void CheckTargets()
    {
        CheckTwice("targets", words.Targets, target => target.Target);

        for (int number = 0; number < (words.Targets?.Count ?? 0); number++)
        {
            TargetWords target = words.Targets![number];
            Check($"targets[{number}].text", target.Text);
            Check($"targets[{number}].again", target.Again);

            if (target.Again is not null && !PreparedEffect.IsChosenTarget(Enum.Parse<TargetGroup>(target.Target.ToString())))
            {
                Add($"targets[{number}].again", "Only a target that begins with 'chosen' is the same one again. Leave it out.");
            }
        }
    }

    private void CheckKinds()
    {
        // The same kinds in another order are the same words, so they are compared in one order.
        CheckTwice("kinds", words.Kinds, kind => kind.Kinds is null ? "" : string.Join(", ", kind.Kinds.Order(StringComparer.Ordinal)));

        for (int number = 0; number < (words.Kinds?.Count ?? 0); number++)
        {
            KindWords kind = words.Kinds![number];

            for (int place = 0; place < (kind.Kinds?.Count ?? 0); place++)
            {
                if (!catalog.Rules.Kinds.ContainsKey(kind.Kinds![place]))
                {
                    Add(
                        $"kinds[{number}].kinds[{place}]",
                        $"There is no kind '{kind.Kinds[place]}'. The kinds in the rules are {CardMistakes.ListNames(catalog.Rules.Kinds.Keys)}.");
                }
            }

            Check($"kinds[{number}].one", kind.One);
            Check($"kinds[{number}].many", kind.Many);
            Check($"kinds[{number}].oneEnemy", kind.OneEnemy);
            Check($"kinds[{number}].enemyAgain", kind.EnemyAgain);
        }

        Check("limits.mostCost", words.Limits?.MostCost, "cards", "cost");
        Check("limits.sameGroup", words.Limits?.SameGroup, "cards");
    }

    /// <summary>Names of keywords and tokens can have any letters, so their mistakes are found in the group around them.</summary>
    private void CheckNames()
    {
        IReadOnlyCollection<string> keywords = [.. catalog.Rules.Keywords?.Keys ?? []];

        foreach (string name in (words.Keywords?.Keys ?? []).Where(name => !keywords.Contains(name)))
        {
            mistakes.Add(new CardMistake("keywords", $"There is no keyword '{name}'. The keywords in the rules are {CardMistakes.ListNames(keywords)}.", name));
        }

        foreach (string name in keywords.Where(name => words.Keywords?.ContainsKey(name) == false))
        {
            Add("keywords", $"The keyword '{name}' is not explained. Add it, or leave 'keywords' out.");
        }

        foreach ((string name, CountedText text) in words.Tokens ?? new Dictionary<string, CountedText>())
        {
            if (catalog.Find(name)?.IsToken != true)
            {
                mistakes.Add(new CardMistake("tokens", $"There is no token '{name}' in the card files. Correct the name, or remove it.", name));
            }
            else
            {
                CheckCounted($"tokens.{name}", text);
            }
        }
    }

    private void CheckTwice<TWords, TKey>(string path, IReadOnlyList<TWords>? list, Func<TWords, TKey> getKey)
    {
        HashSet<TKey> known = [];

        for (int number = 0; number < (list?.Count ?? 0); number++)
        {
            if (!known.Add(getKey(list![number])))
            {
                Add($"{path}[{number}]", "An entry before this one is for the same. Keep one of them.");
            }
        }
    }

    /// <summary>The text for one can leave the amount out, such as "draw a card", but only when there is another text for many.</summary>
    private void CheckCounted(string path, CountedText? text, params string[] names)
    {
        if (text is null)
        {
            return;
        }

        Add($"{path}.one", CardTextTemplate.FindMistake(text.One, names, text.Many is null ? null : EffectPhrase.Amount));
        Check($"{path}.many", text.Many, names);
    }

    private void Check(string path, string? text, params string[] names)
    {
        if (text is not null)
        {
            Add(path, CardTextTemplate.FindMistake(text, names));
        }
    }

    private void Add(string path, string? message)
    {
        if (message is not null)
        {
            mistakes.Add(new CardMistake(path, message));
        }
    }
}
