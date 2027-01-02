// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>What the abilities that always hold change. Nothing of it is kept: it is worked out anew each time, so it can never be out of date.</summary>
internal sealed class LastingEffects(MatchState state)
{
    /// <summary>Everything that they add to one card.</summary>
    public readonly record struct Change(int Attack, int Health, KeywordSet Keywords);

    /// <summary>What they add to a card now. They hold only for cards on the table that fight.</summary>
    public Change GetChange(int card)
    {
        if (!state.Catalog.HasLastingAbilities || !state.IsFighter(card))
        {
            return default;
        }

        Change change = default;
        int side = state.FindSide(card)!.Value;

        for (int sourceSide = 0; sourceSide < MatchPlaces.SideCount; sourceSide++)
        {
            for (int row = 0; row < state.Places.RowCount; row++)
            {
                foreach (int source in state.Table.GetCards(state.Places.GetRow(sourceSide, row)))
                {
                    foreach (PreparedAbility ability in state.GetPrinted(source).LastingAbilities)
                    {
                        if (AbilityCounts.IsTrue(state, ability.If, sourceSide))
                        {
                            change = Add(change, ability, source, sourceSide, card, side);
                        }
                    }
                }
            }
        }

        return change;
    }

    /// <summary>How much more a card in a hand costs now.</summary>
    public int GetCostChange(int card, int side)
    {
        if (!state.Catalog.HasLastingAbilities)
        {
            return 0;
        }

        int change = 0;
        PrintedCard printed = state.GetPrinted(card);

        for (int sourceSide = 0; sourceSide < MatchPlaces.SideCount; sourceSide++)
        {
            for (int row = 0; row < state.Places.RowCount; row++)
            {
                foreach (int source in state.Table.GetCards(state.Places.GetRow(sourceSide, row)))
                {
                    foreach (PreparedAbility ability in state.GetPrinted(source).LastingAbilities)
                    {
                        if (AbilityCounts.IsTrue(state, ability.If, sourceSide))
                        {
                            change += GetCostChange(ability, printed, isOwn: sourceSide == side);
                        }
                    }
                }
            }
        }

        return change;
    }

    private static int GetCostChange(PreparedAbility ability, PrintedCard printed, bool isOwn)
    {
        int change = 0;

        foreach (PreparedEffect effect in ability.Effects)
        {
            bool isMeant = effect.Action == EffectAction.ChangeCost && (effect.Target == TargetGroup.You) == isOwn && effect.Fits(printed);
            change += isMeant ? effect.Amount : 0;
        }

        return change;
    }

    private Change Add(Change change, PreparedAbility ability, int source, int sourceSide, int card, int side)
    {
        foreach (PreparedEffect effect in ability.Effects)
        {
            if (!HoldsFor(effect.Target, isItself: source == card, isOwn: sourceSide == side))
            {
                continue;
            }

            if (effect.Action == EffectAction.Strengthen)
            {
                int times = AbilityCounts.Count(state, effect.ForEach, sourceSide);
                change = change with { Attack = change.Attack + (effect.Amount * times), Health = change.Health + (effect.Health * times) };
            }
            else if (effect.Action == EffectAction.GiveKeyword)
            {
                change = change with { Keywords = change.Keywords.Add(new KeywordSet(effect.Keyword)) };
            }
        }

        return change;
    }

    private static bool HoldsFor(TargetGroup target, bool isItself, bool isOwn)
    {
        return target switch
        {
            TargetGroup.ThisCard => isItself,
            TargetGroup.AllAllies => isOwn,
            TargetGroup.OtherAllies => isOwn && !isItself,
            TargetGroup.AllEnemies => !isOwn,
            TargetGroup.AllOthers => !isItself,
            TargetGroup.AllCards => true,
            _ => false,
        };
    }
}
