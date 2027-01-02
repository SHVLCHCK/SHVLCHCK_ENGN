// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Turns the abilities of the data files into what a match needs. They have no mistakes any more.</summary>
internal sealed class AbilityPreparer(CardCatalog catalog)
{
    private readonly string[] kinds = [.. catalog.Rules.Kinds.Keys];

    public PreparedAbility Prepare(CardAbility ability, int number)
    {
        PreparedEffect[] effects = ability switch
        {
            MomentAbility moment => [.. moment.Effects.Select(Prepare)],
            UsedAbility used => [.. used.Effects.Select(Prepare)],
            AlwaysAbility always => [.. always.Effects.Select(Prepare)],
            _ => throw new InvalidOperationException($"A match does not know {ability.GetType().Name}."),
        };
        return new PreparedAbility
        {
            Number = number,
            Moment = (ability as MomentAbility)?.When,
            If = ability.If,
            Use = ability as UsedAbility,
            IsLasting = ability is AlwaysAbility,
            Effects = effects,
            Chosen = FindChosen(effects),
        };
    }

    private static PreparedEffect? FindChosen(PreparedEffect[] effects)
    {
        PreparedEffect? first = Array.Find(effects, effect => effect.IsChosen);
        return first is null ? null : first with { NeedsCopyable = Array.Exists(effects, effect => effect.IsChosen && effect.NeedsCopyable) };
    }

    private PreparedEffect Prepare(CardEffect effect)
    {
        return effect switch
        {
            DamageEffect damage => new PreparedEffect
            {
                Action = EffectAction.Damage,
                Target = Convert(damage.Target),
                Amount = damage.Amount,
                ForEach = damage.ForEach,
                HealsYou = damage.HealsYou ?? false,
            },
            HealEffect heal => new PreparedEffect
            {
                Action = EffectAction.Heal, Target = Convert(heal.Target), Amount = heal.Amount, ForEach = heal.ForEach,
            },
            CardsEffect cards => PrepareForCards(cards),
            MakeTokensEffect tokens => new PreparedEffect
            {
                Action = EffectAction.MakeTokens,
                Target = Convert(tokens.Player ?? AffectedPlayer.You),
                Amount = tokens.Amount ?? 1,
                Token = catalog.Find(tokens.Token),
            },
            DrawEffect draw => new PreparedEffect
            {
                Action = EffectAction.Draw, Target = Convert(draw.Player ?? AffectedPlayer.You), Amount = draw.Amount, ForEach = draw.ForEach,
            },
            DiscardEffect discard => new PreparedEffect
            {
                Action = EffectAction.Discard, Target = Convert(discard.Player), Amount = discard.Amount,
            },
            PutAwayFromDeckEffect away => new PreparedEffect
            {
                Action = EffectAction.PutAwayFromDeck, Target = Convert(away.Player), Amount = away.Amount,
            },
            FindInDeckEffect find => new PreparedEffect
            {
                Action = EffectAction.FindInDeck,
                Target = TargetGroup.You,
                Kinds = FindKinds(find.Kinds),
                MostCost = find.MostCost,
                NeedsSameGroup = find.SameGroup ?? false,
            },
            BringBackToHandEffect back => new PreparedEffect
            {
                Action = EffectAction.BringBackToHand, Target = TargetGroup.You, Kinds = FindKinds(back.Kinds), MostCost = back.MostCost,
            },
            BringBackToTableEffect back => new PreparedEffect
            {
                Action = EffectAction.BringBackToTable,
                Target = TargetGroup.You,
                Kinds = FindKinds(back.Kinds) ?? [.. catalog.Rules.Kinds.Values.Select(kind => kind.StaysOnTable)],
                MostCost = back.MostCost,
            },
            AddExtraShardsEffect extra => new PreparedEffect
            {
                Action = EffectAction.AddExtraShards, Target = TargetGroup.You, Amount = extra.Amount,
            },
            AddShardsFromDeckEffect shards => new PreparedEffect
            {
                Action = EffectAction.AddShardsFromDeck, Target = TargetGroup.You, Amount = shards.Amount,
            },
            _ => throw new InvalidOperationException($"A match does not know {effect.GetType().Name}."),
        };
    }

    private PreparedEffect PrepareForCards(CardsEffect effect)
    {
        PreparedEffect prepared = effect switch
        {
            StrengthenEffect strengthen => new PreparedEffect
            {
                Action = EffectAction.Strengthen,
                Amount = strengthen.Attack ?? 0,
                Health = strengthen.Health ?? 0,
                ForEach = strengthen.ForEach,
                IsForThisTurn = strengthen.ThisTurn ?? false,
            },
            GiveKeywordEffect give => new PreparedEffect
            {
                Action = EffectAction.GiveKeyword, Keyword = FindKeyword(give.Keyword), IsForThisTurn = give.ThisTurn ?? false,
            },
            DestroyEffect => new PreparedEffect { Action = EffectAction.Destroy },
            SacrificeEffect => new PreparedEffect { Action = EffectAction.Sacrifice },
            ReturnToHandEffect => new PreparedEffect { Action = EffectAction.ReturnToHand },
            ExhaustEffect => new PreparedEffect { Action = EffectAction.Exhaust },
            FreezeEffect => new PreparedEffect { Action = EffectAction.Freeze },
            LeaveFightEffect => new PreparedEffect { Action = EffectAction.LeaveFight },
            TakeOverEffect => new PreparedEffect { Action = EffectAction.TakeOver },
            CopyEffect => new PreparedEffect { Action = EffectAction.Copy, NeedsCopyable = true },
            FightEffect => new PreparedEffect { Action = EffectAction.Fight },
            _ => throw new InvalidOperationException($"A match does not know {effect.GetType().Name}."),
        };
        return prepared with { Target = Convert(effect.Target), Kinds = FindKinds(effect.TargetKinds) };
    }

    private PreparedEffect Prepare(LastingEffect effect)
    {
        return effect switch
        {
            LastingStrength strength => new PreparedEffect
            {
                Action = EffectAction.Strengthen,
                Target = Convert(strength.Target),
                Amount = strength.Attack ?? 0,
                Health = strength.Health ?? 0,
                ForEach = strength.ForEach,
            },
            LastingKeyword keyword => new PreparedEffect
            {
                Action = EffectAction.GiveKeyword, Target = Convert(keyword.Target), Keyword = FindKeyword(keyword.Keyword),
            },
            LastingCost cost => new PreparedEffect
            {
                Action = EffectAction.ChangeCost, Target = Convert(cost.Player), Amount = cost.Amount, Kinds = FindKinds(cost.Kinds),
            },
            _ => throw new InvalidOperationException($"A match does not know {effect.GetType().Name}."),
        };
    }

    /// <summary>The targets have the same names everywhere. Each kind of effect only has those that make sense for it.</summary>
    private static TargetGroup Convert<TTarget>(TTarget target)
        where TTarget : struct, Enum
    {
        return Enum.Parse<TargetGroup>(target.ToString());
    }

    private CardKeyword FindKeyword(string name)
    {
        return catalog.Rules.Keywords![name];
    }

    private bool[]? FindKinds(IReadOnlyList<string>? names)
    {
        return names is null ? null : [.. kinds.Select(names.Contains)];
    }
}
