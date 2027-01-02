// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Finds whom an ability reaches, and whom somebody can choose for it. All targets are numbers of <see cref="TargetNumber"/>.</summary>
internal sealed class AbilityTargets(MatchState state)
{
    // Every card, and both players.
    private readonly int[] choices = new int[state.Cards.Length + MatchPlaces.SideCount];
    private readonly int[] reached = new int[state.Cards.Length + MatchPlaces.SideCount];

    /// <summary>Finds everybody whom a side can choose for an effect now.</summary>
    /// <returns>The targets. They are right until somebody asks again.</returns>
    public ReadOnlySpan<int> FindChoices(PreparedEffect effect, int side)
    {
        int count = 0;

        switch (effect.Target)
        {
            case TargetGroup.ChosenAnybody:
                AddChoices(side, side, ref count);
                AddChoices(1 - side, side, ref count);
                choices[count++] = TargetNumber.OfPlayer(side);
                choices[count++] = TargetNumber.OfPlayer(1 - side);
                break;
            case TargetGroup.ChosenEnemyOrPlayer:
                AddChoices(1 - side, side, ref count);
                choices[count++] = TargetNumber.OfPlayer(1 - side);
                break;
            case TargetGroup.ChosenEnemy:
                AddChoices(1 - side, side, ref count);
                break;
            case TargetGroup.ChosenAlly:
                AddChoices(side, side, ref count);
                break;
            case TargetGroup.ChosenCard:
                AddChoices(side, side, ref count);
                AddChoices(1 - side, side, ref count);
                break;
            case TargetGroup.ChosenAttacker:
                AddAttackers(side, ref count);
                break;
            case TargetGroup.ChosenEnemyOfKind:
                AddKinds(effect, 1 - side, side, ref count);
                break;
            default:
                break;
        }

        return choices.AsSpan(0, count);
    }

    /// <summary>Finds the cards that an effect reaches without a choice. Cards that are not on the table any more are not among them.</summary>
    /// <param name="group">Which cards.</param>
    /// <param name="power">The power with the effect.</param>
    /// <returns>The cards, where a group by chance still has all of them. They are right until somebody asks again.</returns>
    public ReadOnlySpan<int> FindGroup(TargetGroup group, in WaitingPower power)
    {
        int count = 0;
        int itself = state.IsStill(power.Source) ? power.Source.Number : MatchState.NoCard;

        switch (group)
        {
            case TargetGroup.ThisCard:
                AddReached(power.Source, ref count);
                break;
            case TargetGroup.Newcomer:
                AddReached(power.Subject, ref count);
                break;
            case TargetGroup.AllAllies:
                AddFighters(power.Side, MatchState.NoCard, ref count);
                break;
            case TargetGroup.OtherAllies or TargetGroup.RandomOtherAlly:
                AddFighters(power.Side, itself, ref count);
                break;
            case TargetGroup.AllEnemies or TargetGroup.RandomEnemy:
                AddFighters(1 - power.Side, MatchState.NoCard, ref count);
                break;
            case TargetGroup.AllCards or TargetGroup.AllOthers:
                int left = group == TargetGroup.AllOthers ? itself : MatchState.NoCard;
                AddFighters(state.ActiveSide, left, ref count);
                AddFighters(state.OtherSide, left, ref count);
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

    /// <summary>A card that cannot be chosen is safe only from the other side.</summary>
    private bool CanBeChosen(int card, int bySide)
    {
        return state.FindSide(card) == bySide || !state.Has(card, CardKeyword.CannotBeChosen);
    }

    private void AddChoices(int side, int bySide, ref int count)
    {
        for (int row = 0; row < state.Places.RowCount; row++)
        {
            if (!state.Places.DoesRowFight(row))
            {
                continue;
            }

            foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
            {
                if (CanBeChosen(card, bySide))
                {
                    choices[count++] = card;
                }
            }
        }
    }

    private void AddAttackers(int bySide, ref int count)
    {
        foreach (int attacker in state.Attackers)
        {
            if (state.FindSide(attacker) != bySide && CanBeChosen(attacker, bySide))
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
                if (effect.Fits(state.GetPrinted(card)) && CanBeChosen(card, bySide))
                {
                    choices[count++] = card;
                }
            }
        }
    }

    private void AddFighters(int side, int except, ref int count)
    {
        for (int row = 0; row < state.Places.RowCount; row++)
        {
            if (!state.Places.DoesRowFight(row))
            {
                continue;
            }

            foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
            {
                if (card != except)
                {
                    reached[count++] = card;
                }
            }
        }
    }

    private void AddReached(in CardIdentity card, ref int count)
    {
        if (state.IsStill(card) && state.IsOnTable(card.Number))
        {
            reached[count++] = card.Number;
        }
    }
}
