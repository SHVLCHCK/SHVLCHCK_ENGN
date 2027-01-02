// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches;

/// <summary>Finds whom an ability reaches, and whom somebody can choose for it. All targets are numbers of <see cref="TargetNumber"/>.</summary>
internal sealed class AbilityTargets(MatchState state)
{
    // Every card, and both players.
    private readonly int[] choices = new int[state.Cards.Length + MatchPlaces.SideCount];
    private readonly int[] reached = new int[state.Cards.Length + MatchPlaces.SideCount];

    /// <summary>Finds everybody whom a side can choose for an effect now.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="side">The side that chooses.</param>
    /// <param name="itself">The card with the ability, when it is on the table. It never copies itself, because the copy would do it again.</param>
    /// <returns>The targets. They are right until somebody asks again.</returns>
    public ReadOnlySpan<int> FindChoices(PreparedEffect effect, int side, int itself = MatchState.NoCard)
    {
        int count = 0;

        switch (effect.Target)
        {
            case TargetGroup.ChosenAnybody:
                AddChoices(effect, side, side, ref count);
                AddChoices(effect, 1 - side, side, ref count);
                choices[count++] = TargetNumber.OfPlayer(side);
                choices[count++] = TargetNumber.OfPlayer(1 - side);
                break;
            case TargetGroup.ChosenEnemyOrPlayer:
                AddChoices(effect, 1 - side, side, ref count);
                choices[count++] = TargetNumber.OfPlayer(1 - side);
                break;
            case TargetGroup.ChosenEnemy:
                AddChoices(effect, 1 - side, side, ref count);
                break;
            case TargetGroup.ChosenAlly:
                AddChoices(effect, side, side, ref count);
                break;
            case TargetGroup.ChosenCard:
                AddChoices(effect, side, side, ref count);
                AddChoices(effect, 1 - side, side, ref count);
                break;
            case TargetGroup.ChosenAttacker:
                AddAttackers(effect, side, ref count);
                break;
            case TargetGroup.ChosenEnemyOfKind:
                AddKinds(effect, 1 - side, side, ref count);
                break;
            default:
                break;
        }

        return effect.NeedsCopyable ? LeaveOut(itself, choices.AsSpan(0, count)) : choices.AsSpan(0, count);
    }

    /// <summary>Finds the cards that an effect reaches without a choice. Cards that are not on the table any more are not among them.</summary>
    /// <param name="effect">The effect, which says which cards.</param>
    /// <param name="power">The power with the effect.</param>
    /// <returns>The cards, where a group by chance still has all of them. They are right until somebody asks again.</returns>
    public ReadOnlySpan<int> FindGroup(PreparedEffect effect, in WaitingPower power)
    {
        int count = 0;
        int itself = state.IsStill(power.Source) ? power.Source.Number : MatchState.NoCard;

        // A card never copies itself, because the copy would do it again.
        int notCopied = effect.NeedsCopyable ? itself : MatchState.NoCard;

        switch (effect.Target)
        {
            case TargetGroup.ThisCard:
                AddReached(effect, power.Source, ref count);
                break;
            case TargetGroup.Newcomer:
                AddReached(effect, power.Subject, ref count);
                break;
            case TargetGroup.AllAllies:
                AddFighters(effect, power.Side, notCopied, ref count);
                break;
            case TargetGroup.OtherAllies or TargetGroup.RandomOtherAlly:
                AddFighters(effect, power.Side, itself, ref count);
                break;
            case TargetGroup.AllEnemies or TargetGroup.RandomEnemy:
                AddFighters(effect, 1 - power.Side, MatchState.NoCard, ref count);
                break;
            case TargetGroup.AllCards or TargetGroup.AllOthers:
                int left = effect.Target == TargetGroup.AllOthers ? itself : notCopied;
                AddFighters(effect, state.ActiveSide, left, ref count);
                AddFighters(effect, state.OtherSide, left, ref count);
                break;
            default:
                break;
        }

        return reached.AsSpan(0, count);
    }

    /// <summary>Gives one target alone, in the same way as a group.</summary>
    public ReadOnlySpan<int> GetAlone(int target)
    {
        reached[0] = target;
        return reached.AsSpan(0, 1);
    }

    /// <summary>Takes one card out of the targets. The others keep their order.</summary>
    private static ReadOnlySpan<int> LeaveOut(int card, Span<int> found)
    {
        int place = found.IndexOf(card);

        if (place < 0)
        {
            return found;
        }

        found[(place + 1)..].CopyTo(found[place..]);
        return found[..^1];
    }

    /// <summary>A card that cannot be chosen is safe only from the other side.</summary>
    private bool CanBeChosen(int card, int bySide)
    {
        return state.FindSide(card) == bySide || !state.Has(card, CardKeyword.CannotBeChosen);
    }

    private void AddChoices(PreparedEffect effect, int side, int bySide, ref int count)
    {
        for (int row = 0; row < state.Places.RowCount; row++)
        {
            if (!state.Places.DoesRowFight(row))
            {
                continue;
            }

            foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
            {
                if (effect.CanReach(state.GetPrinted(card)) && CanBeChosen(card, bySide))
                {
                    choices[count++] = card;
                }
            }
        }
    }

    private void AddAttackers(PreparedEffect effect, int bySide, ref int count)
    {
        foreach (int attacker in state.Attackers)
        {
            if (state.FindSide(attacker) != bySide && effect.CanReach(state.GetPrinted(attacker)) && CanBeChosen(attacker, bySide))
            {
                choices[count++] = attacker;
            }
        }
    }

    private void AddKinds(PreparedEffect effect, int side, int bySide, ref int count)
    {
        for (int row = 0; row < state.Places.RowCount; row++)
        {
            foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
            {
                if (effect.Fits(state.GetPrinted(card)) && effect.CanReach(state.GetPrinted(card)) && CanBeChosen(card, bySide))
                {
                    choices[count++] = card;
                }
            }
        }
    }

    private void AddFighters(PreparedEffect effect, int side, int except, ref int count)
    {
        for (int row = 0; row < state.Places.RowCount; row++)
        {
            if (!state.Places.DoesRowFight(row))
            {
                continue;
            }

            foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
            {
                if (card != except && effect.CanReach(state.GetPrinted(card)))
                {
                    reached[count++] = card;
                }
            }
        }
    }

    private void AddReached(PreparedEffect effect, in CardIdentity card, ref int count)
    {
        if (state.IsStill(card) && state.IsOnTable(card.Number) && effect.CanReach(state.GetPrinted(card)))
        {
            reached[count++] = card.Number;
        }
    }
}
