// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Does what the effects of abilities say. Each change itself is one of <see cref="MatchTable"/> or <see cref="MatchPiles"/>.</summary>
internal sealed class AbilityEffects(MatchTable table, AbilityTargets targets)
{
    private readonly MatchState state = table.State;
    private readonly MatchPiles piles = new(table);

    /// <param name="effect">What to do.</param>
    /// <param name="power">The power that does it.</param>
    /// <param name="chosen">The target that was chosen, or <see cref="TargetNumber.None"/>.</param>
    public void Do(PreparedEffect effect, in WaitingPower power, int chosen)
    {
        // Counted once before the first target changes anything, and from the side on which the card is now.
        int times = AbilityCounts.Count(state, effect.ForEach, state.FindSide(power.Source));
        int side = power.Side;
        int player = effect.Target == TargetGroup.OtherPlayer ? 1 - side : side;

        switch (effect.Action)
        {
            case EffectAction.MakeTokens:
                MakeTokens(effect, player);
                break;
            case EffectAction.Draw:
                table.Draw(player, effect.Amount * times);
                break;
            case EffectAction.Discard:
                piles.Discard(player, effect.Amount);
                break;
            case EffectAction.PutAwayFromDeck:
                piles.PutAwayFromDeck(player, effect.Amount);
                break;
            case EffectAction.FindInDeck:
                piles.FindInDeck(player, effect, state.GetPrinted(power.Source).Group);
                break;
            case EffectAction.BringBackToHand:
                piles.BringBackToHand(player, effect);
                break;
            case EffectAction.BringBackToTable:
                piles.BringBackToTable(player, effect);
                break;
            case EffectAction.AddExtraShards:
                table.AddExtraShards(player, effect.Amount);
                break;
            case EffectAction.AddShardsFromDeck:
                piles.AddShardsFromDeck(player, effect.Amount);
                break;
            default:
                DoToTargets(effect, power, chosen, times);
                break;
        }
    }

    private void DoToTargets(PreparedEffect effect, in WaitingPower power, int chosen, int times)
    {
        // Who is reached is decided now. Somebody who is gone before their turn comes is left out by the change itself.
        foreach (int target in FindTargets(effect, power, chosen))
        {
            if (state.IsOver)
            {
                return;
            }

            if (TargetNumber.IsPlayer(target))
            {
                DoToPlayer(effect, power, TargetNumber.GetPlayer(target), times);
            }
            else
            {
                DoToCard(effect, power, target, times);
            }
        }
    }

    private ReadOnlySpan<int> FindTargets(PreparedEffect effect, in WaitingPower power, int chosen)
    {
        TargetGroup group = effect.Target;

        if (effect.IsChosen)
        {
            return targets.GetAlone(chosen);
        }

        if (group is TargetGroup.You or TargetGroup.OtherPlayer)
        {
            return targets.GetAlone(TargetNumber.OfPlayer(group == TargetGroup.You ? power.Side : 1 - power.Side));
        }

        ReadOnlySpan<int> found = targets.FindGroup(effect, power);
        bool isByChance = group is TargetGroup.RandomEnemy or TargetGroup.RandomOtherAlly;
        return isByChance && found.Length > 1 ? targets.GetAlone(found[table.Choose(found.Length)]) : found;
    }

    private void DoToPlayer(PreparedEffect effect, in WaitingPower power, int player, int times)
    {
        if (effect.Action == EffectAction.Damage)
        {
            int dealt = table.DamagePlayer(power.Source, player, effect.Amount * times);
            HealForDamage(effect, power, dealt);
        }
        else if (effect.Action == EffectAction.Heal)
        {
            table.HealPlayer(player, effect.Amount * times);
        }
    }

    private void DoToCard(PreparedEffect effect, in WaitingPower power, int card, int times)
    {
        switch (effect.Action)
        {
            case EffectAction.Damage:
                HealForDamage(effect, power, table.DealDamage(power.Source, card, effect.Amount * times));
                break;
            case EffectAction.Heal:
                table.HealCard(card, effect.Amount * times);
                break;
            case EffectAction.Strengthen:
                table.Strengthen(card, effect.Amount * times, effect.Health * times, effect.IsForThisTurn);
                break;
            case EffectAction.GiveKeyword:
                table.GiveKeyword(card, effect.Keyword, effect.IsForThisTurn);
                break;
            case EffectAction.Destroy:
                table.Destroy(card);
                break;
            case EffectAction.Sacrifice:
                table.Destroy(card, isSacrifice: true);
                break;
            case EffectAction.ReturnToHand:
                table.ReturnToHand(card);
                break;
            case EffectAction.Exhaust:
                table.Exhaust(card);
                break;
            case EffectAction.Freeze:
                table.Freeze(card);
                break;
            case EffectAction.LeaveFight:
                table.LeaveFight(card);
                break;
            case EffectAction.TakeOver:
                _ = table.TakeOver(card, power.Side);
                break;
            case EffectAction.Copy when state.IsOnTable(card):
                _ = table.MakeCopy(card, power.Side);
                break;
            case EffectAction.Fight:
                Fight(power.Source, card);
                break;
            default:
                break;
        }
    }

    private void HealForDamage(PreparedEffect effect, in WaitingPower power, int dealt)
    {
        if (effect.HealsYou)
        {
            table.HealPlayer(power.Side, dealt);
        }
    }

    /// <summary>Both attacks are read before any damage is dealt. Then the card with the ability hits first.</summary>
    private void Fight(in CardIdentity fighter, int other)
    {
        if (!state.IsStill(fighter) || !state.IsFighter(fighter.Number) || !state.IsFighter(other))
        {
            return;
        }

        int attack = state.GetAttack(fighter.Number);
        int otherAttack = state.GetAttack(other);
        _ = table.DealDamage(fighter.Number, other, attack);
        _ = table.DealDamage(other, fighter.Number, otherAttack);
    }

    private void MakeTokens(PreparedEffect effect, int side)
    {
        for (int made = 0; made < effect.Amount; made++)
        {
            _ = table.MakeToken(effect.Token!, side);
        }
    }
}
