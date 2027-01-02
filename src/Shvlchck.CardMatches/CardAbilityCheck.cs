// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches;

/// <summary>Finds mistakes in the abilities of a card that no schema can find.</summary>
internal sealed class CardAbilityCheck(CardRulesFile rules, Func<string, CardEntry?> findCard)
{
    private const string OnlyForTable = "is used up when it is played";

    /// <param name="card">The card.</param>
    /// <param name="path">The names that lead to it in the file.</param>
    public IEnumerable<CardMistake> FindMistakes(CardEntry card, string path)
    {
        // A card of an unknown kind has that mistake alone, because all others depend on it.
        if (card.Abilities is null || !rules.Kinds.TryGetValue(card.Kind, out CardKindRules? kind))
        {
            return [];
        }

        AbilityPlace[] places =
        [
            .. card.Abilities.Select((ability, number) => new AbilityPlace(ability, $"{path}.abilities[{number}]", card.Kind, kind)),
        ];
        return [.. places.SelectMany(FindMistakes), .. FindSecondChoice(places)];
    }

    /// <summary>An ability with its place in the file and the kind of its card.</summary>
    private readonly record struct AbilityPlace(CardAbility Ability, string Path, string KindName, CardKindRules Kind)
    {
        public AbilityMoment? Moment => (Ability as MomentAbility)?.When;

        public bool Fights => Kind.Fights ?? false;
    }

    private IEnumerable<CardMistake> FindMistakes(AbilityPlace place)
    {
        return
        [
            .. FindWrongKind(place),
            .. FindWrongCondition(place.Ability.If, $"{place.Path}.if"),
            .. place.Ability switch
            {
                MomentAbility moment => FindWrongEffects(moment.Effects, place),
                UsedAbility used => [.. FindWrongPrice(used, place.Path), .. FindWrongEffects(used.Effects, place)],
                AlwaysAbility always => FindWrongEffects(always.Effects, place),
                _ => [],
            },
        ];
    }

    private IEnumerable<CardMistake> FindWrongKind(AbilityPlace place)
    {
        if (!place.Kind.StaysOnTable && place.Moment != AbilityMoment.Played)
        {
            yield return place.Ability is MomentAbility
                ? new CardMistake($"{place.Path}.when", $"A '{place.KindName}' {OnlyForTable}, so nothing else ever happens to it. Use 'played'.")
                : new CardMistake(
                    $"{place.Path}.kind",
                    $"A '{place.KindName}' {OnlyForTable}, so it cannot have this ability. Use the kind 'moment' with 'played', or another kind of card.");
        }
        else if (!place.Fights && place.Moment is AbilityMoment.Attacks or AbilityMoment.Blocks or AbilityMoment.Damaged or AbilityMoment.HitsPlayer)
        {
            yield return new CardMistake($"{place.Path}.when", $"A '{place.KindName}' does not fight, so this never happens to it. Use another moment.");
        }

        if (place.Moment == AbilityMoment.ShardPut && rules.Shards is null)
        {
            yield return new CardMistake($"{place.Path}.when", "The rules have no 'shards', so this never happens. Use another moment.");
        }
    }

    private IEnumerable<CardMistake> FindWrongCondition(AbilityCondition? condition, string path)
    {
        if (condition is null)
        {
            yield break;
        }

        bool hasLimit = condition.AtLeast is not null || condition.AtMost is not null;

        if (condition.Count is null && hasLimit)
        {
            yield return new CardMistake(path, "'atLeast' and 'atMost' need 'count', which says what is counted, such as 'allies'.");
        }
        else if (condition.Count is not null && !hasLimit)
        {
            yield return new CardMistake($"{path}.count", "It needs 'atLeast' or 'atMost', or else it would always be true.");
        }
        else if (condition.Count is null && condition.IsOwnTurn is null)
        {
            yield return new CardMistake(path, "It says nothing that has to be true. Leave 'if' out, or add 'count' or 'isOwnTurn'.");
        }

        if (condition.AtLeast > condition.AtMost)
        {
            yield return new CardMistake($"{path}.atLeast", $"No number is at least {condition.AtLeast} and at most {condition.AtMost}. Lower it.");
        }

        foreach (CardMistake mistake in FindWrongCount(condition.Count, $"{path}.count"))
        {
            yield return mistake;
        }
    }

    private IEnumerable<CardMistake> FindWrongCount(AbilityCount? count, string path)
    {
        if (count == AbilityCount.Shards)
        {
            return FindMissingShards(path);
        }

        return [];
    }

    private IEnumerable<CardMistake> FindMissingShards(string path)
    {
        if (rules.Shards is null)
        {
            yield return new CardMistake(path, "The rules have no 'shards'. Leave it out, or add 'shards' to the rules.");
        }
    }

    private IEnumerable<CardMistake> FindWrongPrice(UsedAbility ability, string path)
    {
        if (ability.Shards is int price)
        {
            foreach (CardMistake mistake in FindMissingShards($"{path}.shards"))
            {
                yield return mistake;
            }
        }
        else
        {
            price = 0;
        }

        bool hasEnd = ability.Exhausts == true || ability.OncePerTurn == true;
        int returned = ability.Effects.OfType<AddExtraShardsEffect>().Sum(effect => effect.Amount);

        if (!hasEnd && price == 0)
        {
            yield return new CardMistake(path, "It costs nothing, so it could be used without end. Add 'shards', 'exhausts' or 'oncePerTurn'.");
        }
        else if (!hasEnd && returned >= price)
        {
            yield return new CardMistake(
                path, $"It costs {price} shards and gives {returned} back, so it could be used without end. Add 'exhausts' or 'oncePerTurn'.");
        }
    }

    private IEnumerable<CardMistake> FindWrongEffects<TEffect>(IReadOnlyList<TEffect> effects, AbilityPlace place)
        where TEffect : notnull
    {
        if (effects.Count == 0)
        {
            yield return new CardMistake($"{place.Path}.effects", "It does nothing. Add at least one effect, or remove the ability.");
        }

        for (int number = 0; number < effects.Count; number++)
        {
            string path = $"{place.Path}.effects[{number}]";
            IEnumerable<CardMistake> mistakes = effects[number] switch
            {
                CardEffect effect => [.. FindWrongEffect(effect, place, path), .. FindWrongTarget(effect, place, path)],
                LastingEffect effect => FindWrongEffect(effect, place, path),
                _ => [],
            };

            foreach (CardMistake mistake in mistakes)
            {
                yield return mistake;
            }
        }

        foreach (CardMistake mistake in FindDifferentChoices([.. effects.OfType<CardEffect>()], place.Path))
        {
            yield return mistake;
        }
    }

    private IEnumerable<CardMistake> FindWrongEffect(CardEffect effect, AbilityPlace place, string path)
    {
        return effect switch
        {
            DamageEffect damage => FindWrongCount(damage.ForEach, $"{path}.forEach"),
            HealEffect heal => FindWrongCount(heal.ForEach, $"{path}.forEach"),
            DrawEffect draw => FindWrongCount(draw.ForEach, $"{path}.forEach"),
            StrengthenEffect strengthen =>
                [.. FindNoChange(strengthen.Attack, strengthen.Health, path), .. FindWrongCount(strengthen.ForEach, $"{path}.forEach")],
            GiveKeywordEffect give => FindWrongKeyword(give.Keyword, $"{path}.keyword"),
            CopyEffect => FindNoTokens(path),
            FightEffect => FindWrongFighter(place, path),
            MakeTokensEffect tokens => [.. FindWrongToken(tokens.Token, $"{path}.token"), .. FindNoTokens(path)],
            FindInDeckEffect find => FindWrongKinds(find.Kinds, $"{path}.kinds"),
            BringBackToHandEffect back => FindWrongKinds(back.Kinds, $"{path}.kinds"),
            BringBackToTableEffect back => FindWrongKinds(back.Kinds, $"{path}.kinds", haveToStay: true),
            AddExtraShardsEffect or AddShardsFromDeckEffect => FindMissingShards(path),
            _ => [],
        };
    }

    private IEnumerable<CardMistake> FindWrongEffect(LastingEffect effect, AbilityPlace place, string path)
    {
        return effect switch
        {
            LastingStrength strength =>
            [
                .. FindNoChange(strength.Attack, strength.Health, path),
                .. FindWrongCount(strength.ForEach, $"{path}.forEach"),
                .. FindWrongOwnTarget(strength.Target == LastingTarget.ThisCard, place, path),
            ],
            LastingKeyword keyword =>
            [
                .. FindWrongKeyword(keyword.Keyword, $"{path}.keyword"),
                .. FindWrongOwnTarget(keyword.Target == LastingTarget.ThisCard, place, path),
            ],
            LastingCost cost =>
            [
                .. cost.Amount == 0 ? [new CardMistake($"{path}.amount", "It changes nothing. Use another number than 0.")] : Array.Empty<CardMistake>(),
                .. FindWrongKinds(cost.Kinds, $"{path}.kinds"),
                .. FindMissingShards(path),
            ],
            _ => [],
        };
    }

    private IEnumerable<CardMistake> FindWrongTarget(CardEffect effect, AbilityPlace place, string path)
    {
        if (FindTarget(effect) is not TargetGroup target)
        {
            return [];
        }

        return target switch
        {
            TargetGroup.Newcomer when place.Moment != AbilityMoment.AllyEnters =>
                [new CardMistake($"{path}.target", "Only an ability with the moment 'allyEnters' has a newcomer. Use another target.")],
            TargetGroup.ChosenAttacker when place.Kind.IsReaction != true =>
                [new CardMistake($"{path}.target", $"A '{place.KindName}' is no reaction, so nobody attacks when it is played. Use another target.")],
            TargetGroup.ThisCard => FindWrongItself(effect, place, path),
            TargetGroup.ChosenEnemyOfKind => FindWrongTargetKinds((CardsEffect)effect, path),
            _ when effect is CardsEffect { TargetKinds: not null } =>
                [new CardMistake($"{path}.targetKinds", "It is only for the target 'chosenEnemyOfKind'. Leave it out, or use that target.")],
            _ => [],
        };
    }

    private static IEnumerable<CardMistake> FindWrongItself(CardEffect effect, AbilityPlace place, string path)
    {
        bool isForFighters = effect is DamageEffect or HealEffect or StrengthenEffect or GiveKeywordEffect or LeaveFightEffect;

        if (effect is FightEffect)
        {
            return [new CardMistake($"{path}.target", "A card cannot fight itself. Use another target.")];
        }

        if (effect is CopyEffect)
        {
            return [new CardMistake($"{path}.target", "A card never copies itself, because the copy would do it again. Use another target.")];
        }

        return !place.Kind.StaysOnTable
                ? [new CardMistake($"{path}.target", $"A '{place.KindName}' {OnlyForTable}, so it cannot be a target. Use another one.")]
            : place.Moment == AbilityMoment.Dies
                ? [new CardMistake($"{path}.target", "The card is gone when this happens, so it cannot be a target. Use another one.")]
            : FindWrongOwnTarget(isForFighters, place, path);
    }

    private static IEnumerable<CardMistake> FindWrongOwnTarget(bool hasToFight, AbilityPlace place, string path)
    {
        if (hasToFight && !place.Fights && place.Kind.StaysOnTable)
        {
            yield return new CardMistake($"{path}.target", $"A '{place.KindName}' does not fight, so this does nothing to it. Use another target.");
        }
    }

    private IEnumerable<CardMistake> FindWrongTargetKinds(CardsEffect effect, string path)
    {
        return effect.TargetKinds is null or { Count: 0 }
            ? [new CardMistake($"{path}.target", "It needs 'targetKinds' with at least one kind of the rules.")]
            : FindWrongKinds(effect.TargetKinds, $"{path}.targetKinds", haveToStay: true);
    }

    /// <summary>A player chooses once for each ability, so all of its effects have the same choice.</summary>
    private static IEnumerable<CardMistake> FindDifferentChoices(IReadOnlyList<CardEffect> effects, string path)
    {
        CardEffect? first = null;

        for (int number = 0; number < effects.Count; number++)
        {
            if (FindTarget(effects[number]) is not TargetGroup target || !PreparedEffect.IsChosenTarget(target))
            {
                continue;
            }

            first ??= effects[number];
            bool hasSameKinds = (FindTargetKinds(first) ?? []).SequenceEqual(FindTargetKinds(effects[number]) ?? []);

            if (FindTarget(first) != target || !hasSameKinds)
            {
                yield return new CardMistake(
                    $"{path}.effects[{number}].target",
                    "An ability can have only one chosen target, and an effect before this one has another. Use the same for both, or make two cards of it.");
            }
        }
    }

    /// <summary>A card is played with one target, so only one of its abilities can ask for it.</summary>
    private static IEnumerable<CardMistake> FindSecondChoice(IEnumerable<AbilityPlace> places)
    {
        return places
            .Where(place => place.Ability is MomentAbility { When: AbilityMoment.Played } played
                && played.Effects.Any(effect => FindTarget(effect) is TargetGroup target && PreparedEffect.IsChosenTarget(target)))
            .Skip(1)
            .Select(place => new CardMistake(
                place.Path, "Another ability with 'played' has a chosen target already, and a player chooses only one. Put the effects into one ability."));
    }

    private static TargetGroup? FindTarget(CardEffect effect)
    {
        return effect switch
        {
            DamageEffect damage => Enum.Parse<TargetGroup>(damage.Target.ToString()),
            HealEffect heal => Enum.Parse<TargetGroup>(heal.Target.ToString()),
            CardsEffect cards => Enum.Parse<TargetGroup>(cards.Target.ToString()),
            _ => null,
        };
    }

    private static IReadOnlyList<string>? FindTargetKinds(CardEffect effect)
    {
        return (effect as CardsEffect)?.TargetKinds;
    }

    private static IEnumerable<CardMistake> FindNoChange(int? attack, int? health, string path)
    {
        if ((attack ?? 0) == 0 && (health ?? 0) == 0)
        {
            yield return new CardMistake(path, "It changes nothing. Give it 'attack', 'health' or both, with another number than 0.");
        }
    }

    private IEnumerable<CardMistake> FindWrongKeyword(string name, string path)
    {
        if (rules.Keywords?.ContainsKey(name) != true)
        {
            yield return new CardMistake(
                path, $"There is no keyword '{name}'. The keywords in the rules are {CardMistakes.ListNames(rules.Keywords?.Keys ?? [])}.");
        }
    }

    private IEnumerable<CardMistake> FindWrongKinds(IReadOnlyList<string>? names, string path, bool haveToStay = false)
    {
        for (int number = 0; number < (names?.Count ?? 0); number++)
        {
            if (!rules.Kinds.TryGetValue(names![number], out CardKindRules? kind))
            {
                yield return new CardMistake(
                    $"{path}[{number}]", $"There is no kind '{names[number]}'. The kinds in the rules are {CardMistakes.ListNames(rules.Kinds.Keys)}.");
            }
            else if (haveToStay && !kind.StaysOnTable)
            {
                yield return new CardMistake($"{path}[{number}]", $"A '{names[number]}' does not stay on the table. Use a kind that does.");
            }
        }
    }

    private static IEnumerable<CardMistake> FindWrongFighter(AbilityPlace place, string path)
    {
        if (!place.Fights)
        {
            yield return new CardMistake(path, $"A '{place.KindName}' does not fight, so it cannot do this. Use 'damage', or another kind of card.");
        }
        else if (place.Moment == AbilityMoment.Dies)
        {
            yield return new CardMistake(path, "The card is gone when this happens, so it cannot fight. Use another moment.");
        }
    }

    private IEnumerable<CardMistake> FindWrongToken(string name, string path)
    {
        CardEntry? token = findCard(name);

        if (token is null)
        {
            yield return new CardMistake(path, $"There is no card '{name}' in any of the card files. Add it with 'isToken', or correct the name.");
        }
        else if (token.IsToken != true)
        {
            yield return new CardMistake(path, $"The card '{name}' is no token. Use one with 'isToken', or add that to this card.");
        }
    }

    private IEnumerable<CardMistake> FindNoTokens(string path)
    {
        if ((rules.MostTokens ?? 0) == 0)
        {
            yield return new CardMistake(path, "The rules allow no tokens and copies, so none could come. Add 'mostTokens' to the rules.");
        }
    }
}
