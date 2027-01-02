// 270101_code
// 270101_documentation
using System.Globalization;

namespace Shvlchck.CardMatches;

/// <summary>Writes the abilities of cards with the words of a game, and notes each word that is missing.</summary>
internal sealed class CardTextWriter(CardWordsFile words, CardCatalog catalog)
{
    private readonly Dictionary<(string Path, string Word), CardMistake> missing = [];
    private PrintedCard? card;
    private bool hasNamedChosen;

    /// <summary>The words that were missing so far, each one once.</summary>
    public IReadOnlyCollection<CardMistake> Missing => missing.Values;

    /// <summary>Writes the line above the abilities, or gives null for a card without one.</summary>
    public string? WriteKeywords(PrintedCard written)
    {
        string[] names = [.. written.Keywords.ToList().Select(keyword => catalog.Rules.FindName(keyword)!)];
        return names.Length == 0 ? null : Join(words.Joins.List, names);
    }

    /// <summary>Writes the line about shards that stay spent, or gives null for a card that spends none of the next turn.</summary>
    public string? WriteLockedShards(PrintedCard written)
    {
        card = written;
        return written.LocksShards == 0 ? null : Finish(Say("", "locksShards", words.LocksShards, written.LocksShards != 1, (EffectPhrase.Amount, Write(written.LocksShards))));
    }

    public string WriteAbility(PrintedCard written, CardAbility ability)
    {
        card = written;
        hasNamedChosen = false;
        return Finish(ability switch
        {
            MomentAbility moment => WriteMoment(moment, WriteCondition(moment.If, Join(words.Joins.Then, moment.Effects.Select(Write)))),
            UsedAbility used => WritePrice(used, WriteCondition(used.If, Join(words.Joins.Then, used.Effects.Select(Write)))),
            AlwaysAbility always => WriteCondition(always.If, Join(words.Joins.And, always.Effects.Select(Write))),
            _ => throw new InvalidOperationException($"There are no words for {ability.GetType().Name}."),
        });
    }

    private string Finish(string text)
    {
        return CardTextTemplate.Fill(words.Joins.Sentence, ("text", CardTextTemplate.BeginBig(text)));
    }

    /// <summary>A card that is used up has no other moment than being played, so nothing is said about it.</summary>
    private string WriteMoment(MomentAbility ability, string effects)
    {
        return card!.KindRules.StaysOnTable
            ? Fill("moments", ability.When, words.Moments?.FirstOrDefault(moment => moment.When == ability.When)?.Text, ("effects", effects))
            : effects;
    }

    private string WritePrice(UsedAbility ability, string effects)
    {
        List<string> parts = [];

        if (ability.OncePerTurn == true)
        {
            parts.Add(Fill("price", "oncePerTurn", words.Price?.OncePerTurn));
        }

        if (ability.Shards is int shards)
        {
            parts.Add(Say("price", "shards", words.Price?.Shards, shards != 1, (EffectPhrase.Amount, Write(shards))));
        }

        if (ability.Exhausts == true)
        {
            parts.Add(Fill("price", "exhausts", words.Price?.Exhausts));
        }

        return Fill("price", "text", words.Price?.Text, ("price", Join(words.Joins.List, parts)), ("effects", effects));
    }

    /// <summary>Puts the words of a condition around the effects.</summary>
    private string WriteCondition(AbilityCondition? condition, string effects)
    {
        if (condition is null)
        {
            return effects;
        }

        string text = condition.Count is AbilityCount count ? WriteCount(count, condition, effects) : effects;
        return condition.IsOwnTurn switch
        {
            true => Fill("turns", "own", words.Turns?.Own, ("effects", text)),
            false => Fill("turns", "other", words.Turns?.Other, ("effects", text)),
            null => text,
        };
    }

    private string WriteCount(AbilityCount count, AbilityCondition condition, string effects)
    {
        (int place, CountWords? counted) = FindCount(count);
        string path = counted is null ? "counts" : $"counts[{place}]";

        if (condition is { AtLeast: int least, AtMost: int most })
        {
            return Fill(path, Name(count, "between"), counted?.Between, ("least", Write(least)), ("most", Write(most)), ("effects", effects));
        }

        bool isLeast = condition.AtLeast is not null;
        int limit = condition.AtLeast ?? condition.AtMost!.Value;
        return Say(
            path, Name(count, isLeast ? "atLeast" : "atMost"), isLeast ? counted?.AtLeast : counted?.AtMost, limit != 1, (EffectPhrase.Amount, Write(limit)), ("effects", effects));
    }

    private (int Place, CountWords? Words) FindCount(AbilityCount count)
    {
        int place = (words.Counts ?? []).Select(entry => entry.Count).ToList().IndexOf(count);
        return (place, place < 0 ? null : words.Counts![place]);
    }

    private string Write(CardEffect effect)
    {
        return effect switch
        {
            DamageEffect damage => WriteAmount(
                damage.HealsYou == true ? EffectPhrase.DamageThatHeals : EffectPhrase.Damage, damage.Amount, damage.ForEach, DescribeTarget(damage.Target).Text),
            HealEffect heal => WriteAmount(EffectPhrase.Heal, heal.Amount, heal.ForEach, DescribeTarget(heal.Target).Text),
            StrengthenEffect strengthen => WriteStrength(
                strengthen.ThisTurn == true ? EffectPhrase.StrengthenThisTurn : EffectPhrase.Strengthen,
                strengthen.Attack,
                strengthen.Health,
                strengthen.ForEach,
                DescribeTarget(strengthen)),
            GiveKeywordEffect give => WriteKeyword(
                give.ThisTurn == true ? EffectPhrase.GiveKeywordThisTurn : EffectPhrase.GiveKeyword, give.Keyword, DescribeTarget(give)),
            CardsEffect cards => WriteForCards(cards),
            MakeTokensEffect tokens => WriteTokens(tokens),
            DrawEffect draw => WriteAmount(IsOther(draw.Player) ? EffectPhrase.OtherDraws : EffectPhrase.Draw, draw.Amount, draw.ForEach),
            DiscardEffect discard => WriteAmount(IsOther(discard.Player) ? EffectPhrase.OtherDiscards : EffectPhrase.Discard, discard.Amount),
            PutAwayFromDeckEffect away => WriteAmount(IsOther(away.Player) ? EffectPhrase.OtherPutsAway : EffectPhrase.PutAwayFromDeck, away.Amount),
            FindInDeckEffect find => WriteCards(EffectPhrase.FindInDeck, DescribeCard(find.Kinds, find.MostCost, find.SameGroup == true)),
            BringBackToHandEffect back => WriteCards(EffectPhrase.BringBackToHand, DescribeCard(back.Kinds, back.MostCost)),
            BringBackToTableEffect back => WriteCards(EffectPhrase.BringBackToTable, DescribeCard(back.Kinds, back.MostCost)),
            AddExtraShardsEffect extra => WriteAmount(EffectPhrase.AddExtraShards, extra.Amount),
            AddShardsFromDeckEffect shards => WriteAmount(EffectPhrase.AddShardsFromDeck, shards.Amount),
            _ => throw new InvalidOperationException($"There are no words for {effect.GetType().Name}."),
        };
    }

    private string Write(LastingEffect effect)
    {
        return effect switch
        {
            LastingStrength strength => WriteStrength(
                EffectPhrase.StrengthenAlways, strength.Attack, strength.Health, strength.ForEach, DescribeTarget(strength.Target)),
            LastingKeyword keyword => WriteKeyword(EffectPhrase.GiveKeywordAlways, keyword.Keyword, DescribeTarget(keyword.Target)),
            LastingCost cost => WriteCost(cost),
            _ => throw new InvalidOperationException($"There are no words for {effect.GetType().Name}."),
        };
    }

    private string WriteForCards(CardsEffect effect)
    {
        EffectPhrase phrase = effect switch
        {
            DestroyEffect => EffectPhrase.Destroy,
            SacrificeEffect => EffectPhrase.Sacrifice,
            ReturnToHandEffect => EffectPhrase.ReturnToHand,
            ExhaustEffect => EffectPhrase.Exhaust,
            FreezeEffect => EffectPhrase.Freeze,
            LeaveFightEffect => EffectPhrase.LeaveFight,
            TakeOverEffect => EffectPhrase.TakeOver,
            CopyEffect => EffectPhrase.Copy,
            FightEffect => EffectPhrase.Fight,
            _ => throw new InvalidOperationException($"There are no words for {effect.GetType().Name}."),
        };
        (string target, bool isMany) = DescribeTarget(effect);
        return Say(phrase, isMany, (EffectPhrase.Target, target));
    }

    private string WriteAmount(EffectPhrase phrase, int amount, AbilityCount? forEach = null, string target = "")
    {
        return WriteForEach(forEach, Say(phrase, amount != 1, (EffectPhrase.Amount, Write(amount)), (EffectPhrase.Target, target)));
    }

    private string WriteStrength(EffectPhrase phrase, int? attack, int? health, AbilityCount? forEach, (string Text, bool IsMany) target)
    {
        return WriteForEach(
            forEach, Say(phrase, target.IsMany, (EffectPhrase.Target, target.Text), ("attack", WriteSigned(attack)), ("health", WriteSigned(health))));
    }

    private string WriteKeyword(EffectPhrase phrase, string keyword, (string Text, bool IsMany) target)
    {
        return Say(phrase, target.IsMany, (EffectPhrase.Target, target.Text), ("keyword", keyword));
    }

    private string WriteCards(EffectPhrase phrase, string cards)
    {
        return Say(phrase, isMany: false, ("cards", cards));
    }

    private string WriteTokens(MakeTokensEffect effect)
    {
        bool isMany = effect.Amount > 1;
        string token = Say("tokens", effect.Token, words.Tokens?.GetValueOrDefault(effect.Token), isMany);
        EffectPhrase phrase = IsOther(effect.Player) ? EffectPhrase.OtherGetsTokens : EffectPhrase.MakeTokens;
        return Say(phrase, isMany, (EffectPhrase.Amount, Write(effect.Amount ?? 1)), ("token", token));
    }

    private string WriteCost(LastingCost cost)
    {
        EffectPhrase phrase = (IsOther(cost.Player), cost.Amount < 0) switch
        {
            (false, true) => EffectPhrase.CostLess,
            (false, false) => EffectPhrase.CostMore,
            (true, true) => EffectPhrase.OtherCostLess,
            (true, false) => EffectPhrase.OtherCostMore,
        };
        int amount = Math.Abs(cost.Amount);
        string cards = FindKinds(cost.Kinds, "many", kind => kind.Many);
        return Say(phrase, amount != 1, (EffectPhrase.Amount, Write(amount)), ("cards", cards));
    }

    private string WriteForEach(AbilityCount? count, string effect)
    {
        if (count is not AbilityCount counted)
        {
            return effect;
        }

        (int place, CountWords? found) = FindCount(counted);
        return Fill(found is null ? "counts" : $"counts[{place}]", Name(counted, "forEach"), found?.ForEach, ("effect", effect));
    }

    private (string Text, bool IsMany) DescribeTarget(CardsEffect effect)
    {
        if (effect.Target != CardTarget.ChosenEnemyOfKind)
        {
            return DescribeTarget(effect.Target);
        }

        string text = hasNamedChosen
            ? FindKinds(effect.TargetKinds, "enemyAgain", kind => kind.EnemyAgain)
            : FindKinds(effect.TargetKinds, "oneEnemy", kind => kind.OneEnemy);
        hasNamedChosen = true;
        return (text, IsMany: false);
    }

    /// <summary>The targets have the same names everywhere, so the words are needed only once.</summary>
    private (string Text, bool IsMany) DescribeTarget<TTarget>(TTarget target)
        where TTarget : struct, Enum
    {
        EffectTarget wanted = Enum.Parse<EffectTarget>(target.ToString());
        int place = (words.Targets ?? []).Select(entry => entry.Target).ToList().IndexOf(wanted);
        TargetWords? found = place < 0 ? null : words.Targets![place];

        // All chosen targets of an ability are the same one, and the text has to say so.
        bool isAgain = hasNamedChosen && PreparedEffect.IsChosenTarget(Enum.Parse<TargetGroup>(wanted.ToString()));
        hasNamedChosen |= PreparedEffect.IsChosenTarget(Enum.Parse<TargetGroup>(wanted.ToString()));

        string text = isAgain && found is not null
            ? Fill($"targets[{place}]", Name(wanted, "again"), found.Again)
            : Fill("targets", wanted, found?.Text);
        return (text, found?.IsMany == true);
    }

    private string DescribeCard(IReadOnlyList<string>? kinds, int? mostCost, bool hasSameGroup = false)
    {
        string card = FindKinds(kinds, "one", kind => kind.One);
        card = hasSameGroup ? Fill("limits", "sameGroup", words.Limits?.SameGroup, ("cards", card)) : card;
        return mostCost is int cost ? Fill("limits", "mostCost", words.Limits?.MostCost, ("cards", card), ("cost", Write(cost))) : card;
    }

    private string FindKinds(IReadOnlyList<string>? kinds, string form, Func<KindWords, string?> find)
    {
        KindWords? found = words.Kinds?.FirstOrDefault(
            entry => entry.Kinds is null || kinds is null ? entry.Kinds is null && kinds is null : entry.Kinds.ToHashSet().SetEquals(kinds));
        string name = kinds is null ? "all cards" : string.Join(" and ", kinds);
        return Fill("kinds", $"{form} for {name}", found is null ? null : find(found));
    }

    private string Say(EffectPhrase phrase, bool isMany, params ReadOnlySpan<(string Name, string Value)> values)
    {
        return Say("effects", phrase.Name, words.Effects is null ? null : phrase.Find(words.Effects), isMany, values);
    }

    private string Say(string path, string word, CountedText? text, bool isMany, params ReadOnlySpan<(string Name, string Value)> values)
    {
        return Fill(path, word, isMany ? text?.Many ?? text?.One : text?.One, values);
    }

    private string Fill<TWord>(string path, TWord word, string? text, params ReadOnlySpan<(string Name, string Value)> values)
        where TWord : struct, Enum
    {
        return Fill(path, Name(word), text, values);
    }

    /// <summary>Fills a text, or notes that it is missing.</summary>
    private string Fill(string path, string word, string? text, params ReadOnlySpan<(string Name, string Value)> values)
    {
        if (text is null)
        {
            NoteMissing(path, word);
            return "";
        }

        return CardTextTemplate.Fill(text, values);
    }

    /// <summary>A whole group that is missing has no place in the file, so it is noted once, at the beginning.</summary>
    private void NoteMissing(string path, string word)
    {
        string group = path.Split('[')[0];

        if (path.Length > 0 && !HasGroup(group))
        {
            missing.TryAdd(("", group), new CardMistake("", $"There is no '{group}', and the card '{card!.Name}' needs the words for '{word}' in it. Add it."));
        }
        else
        {
            missing.TryAdd((path, word), new CardMistake(path, $"There are no words for '{word}', and the card '{card!.Name}' needs them. Add them."));
        }
    }

    private bool HasGroup(string group)
    {
        return group switch
        {
            "moments" => words.Moments,
            "price" => words.Price,
            "turns" => words.Turns,
            "counts" => words.Counts,
            "effects" => words.Effects,
            "targets" => words.Targets,
            "kinds" => words.Kinds,
            "limits" => words.Limits,
            "tokens" => (object?)words.Tokens,
            _ => throw new InvalidOperationException($"The words have no group '{group}'."),
        } is not null;
    }

    private static string Join(string joint, IEnumerable<string> parts)
    {
        return parts.Aggregate((first, second) => CardTextTemplate.Fill(joint, ("first", first), ("second", second)));
    }

    /// <summary>The name of a value as the data files have it, such as <c>turnBegins</c>.</summary>
    private static string Name<TValue>(TValue value)
        where TValue : struct, Enum
    {
        string name = value.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    private static string Name<TValue>(TValue value, string part)
        where TValue : struct, Enum
    {
        return $"{part} of {Name(value)}";
    }

    private static string Write(int number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }

    private static string WriteSigned(int? number)
    {
        return (number ?? 0).ToString("+0;-0;+0", CultureInfo.InvariantCulture);
    }

    private static bool IsOther(AffectedPlayer? player)
    {
        return player == AffectedPlayer.OtherPlayer;
    }
}
