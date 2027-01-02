// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches;

/// <summary>A fight: the attack, the reactions, who blocks, and two rounds of damage.</summary>
internal sealed class MatchFight(MatchTable table, MatchPermissions permissions)
{
    /// <summary>Damage that goes to the player and not to a card.</summary>
    private const int ThePlayer = MatchState.NoCard;

    private readonly MatchState state = table.State;
    private readonly List<Hit> hits = [];

    /// <summary>Damage that was worked out, and is dealt when all of a round is known.</summary>
    private readonly record struct Hit(int Source, int Target, int Amount);

    public void Attack(IReadOnlyList<int> attackers)
    {
        int side = state.ActiveSide;
        state.Sides[side].HasAttacked = true;

        if (attackers.Count == 0)
        {
            return;
        }

        for (int index = 0; index < attackers.Count; index++)
        {
            int card = attackers[index];
            state.AddAttacker(card);
            state.Cards[card].Set(CardMarks.IsExhausted, true);
            table.Write(MatchEventKind.Attacked, side, card);
            WriteKeywordsOfAttacker(card);
        }

        for (int index = 0; index < attackers.Count; index++)
        {
            table.Notice(MatchMoment.Attacks, attackers[index], side);
        }

        table.Settle();
        GoOn();
    }

    /// <summary>Goes on after the attack or a reaction: with another reaction, the blocks, or the damage.</summary>
    public void GoOn()
    {
        if (state.IsOver)
        {
            return;
        }

        if (state.Attackers.Length == 0)
        {
            End();
        }
        else if (permissions.CanReact())
        {
            state.Phase = MatchPhase.Reaction;
        }
        else
        {
            StopReacting();
        }
    }

    public void StopReacting()
    {
        if (permissions.CanAnybodyBlock())
        {
            state.Phase = MatchPhase.Block;
        }
        else
        {
            DealAllDamage();
        }
    }

    /// <summary>Blocks, where the blockers of one attacker come together, in the order in which the attackers were first named.</summary>
    public void Block(IReadOnlyList<MatchBlock> blocks)
    {
        for (int first = 0; first < blocks.Count; first++)
        {
            int attacker = blocks[first].Attacker;

            if (state.Cards[attacker].Is(CardMarks.WasBlocked))
            {
                continue;
            }

            for (int index = first; index < blocks.Count; index++)
            {
                if (blocks[index].Attacker == attacker)
                {
                    state.AddBlock(blocks[index]);
                    table.Write(MatchEventKind.Blocked, state.OtherSide, blocks[index].Blocker, attacker);
                    WriteKeywordOfBlocker(blocks[index].Blocker, attacker);
                }
            }
        }

        for (int index = 0; index < state.Blocks.Length; index++)
        {
            table.Notice(MatchMoment.Blocks, state.Blocks[index].Blocker, state.OtherSide);
        }

        table.Settle();

        if (!state.IsOver)
        {
            DealAllDamage();
        }
    }

    private void DealAllDamage()
    {
        state.Phase = MatchPhase.Turn;
        DealDamage(isFirstRound: true);

        if (!state.IsOver)
        {
            DealDamage(isFirstRound: false);
        }

        if (!state.IsOver)
        {
            End();
        }
    }

    private void End()
    {
        state.ClearFight();
        state.Phase = MatchPhase.Turn;
    }

    /// <summary>Works out all damage of a round before any of it is dealt, so that both sides strike at the same time.</summary>
    private void DealDamage(bool isFirstRound)
    {
        hits.Clear();

        foreach (int attacker in state.Attackers)
        {
            if (StrikesIn(attacker, isFirstRound))
            {
                AddHitsOf(attacker);
            }

            foreach (MatchBlock block in state.Blocks)
            {
                if (block.Attacker == attacker && StrikesIn(block.Blocker, isFirstRound))
                {
                    hits.Add(new Hit(block.Blocker, attacker, state.GetAttack(block.Blocker)));
                }
            }
        }

        foreach (Hit hit in hits)
        {
            if (state.IsOver)
            {
                return;
            }

            WriteKeywordsOfHit(hit, isFirstRound);

            if (hit.Target == ThePlayer)
            {
                table.HitPlayer(hit.Source, state.OtherSide, hit.Amount);
            }
            else
            {
                table.HitCard(hit.Source, hit.Target, hit.Amount);
            }
        }

        table.Settle();
    }

    private void WriteKeywordsOfAttacker(int card)
    {
        if (!table.IsWritten)
        {
            return;
        }

        if (state.Cards[card].EnteredTurn == state.Turn)
        {
            table.WriteKeyword(CardKeyword.AttacksAtOnce, card);
        }

        table.WriteKeyword(CardKeyword.Flies, card);
        table.WriteKeyword(CardKeyword.CannotBeBlocked, card);
    }

    private void WriteKeywordOfBlocker(int blocker, int attacker)
    {
        if (table.IsWritten && state.Has(attacker, CardKeyword.Flies) && !state.Has(blocker, CardKeyword.Flies))
        {
            table.WriteKeyword(CardKeyword.BlocksFlying, blocker, attacker);
        }
    }

    private void WriteKeywordsOfHit(in Hit hit, bool isFirstRound)
    {
        if (!table.IsWritten || hit.Amount <= 0)
        {
            return;
        }

        if (!isFirstRound)
        {
            table.WriteKeyword(CardKeyword.StrikesTwice, hit.Source, hit.Target);
        }
        else if (hit.Target != ThePlayer)
        {
            table.WriteKeyword(CardKeyword.StrikesFirst, hit.Source, hit.Target);
        }

        if (hit.Target == ThePlayer && state.Cards[hit.Source].Is(CardMarks.WasBlocked))
        {
            table.WriteKeyword(CardKeyword.Pierces, hit.Source, amount: hit.Amount);
        }
    }

    private bool StrikesIn(int card, bool isFirstRound)
    {
        return state.Has(card, CardKeyword.StrikesTwice) || state.Has(card, CardKeyword.StrikesFirst) == isFirstRound;
    }

    private void AddHitsOf(int attacker)
    {
        int left = state.GetAttack(attacker);
        bool pierces = state.Has(attacker, CardKeyword.Pierces);
        int blockersLeft = CountBlockers(attacker);

        foreach (MatchBlock block in state.Blocks)
        {
            if (block.Attacker != attacker || left == 0)
            {
                continue;
            }

            blockersLeft--;
            bool takesTheRest = blockersLeft == 0 && !pierces;
            int given = takesTheRest ? left : Math.Min(left, GetNeededDamage(attacker, block.Blocker));
            hits.Add(new Hit(attacker, block.Blocker, given));
            left -= given;
        }

        // Somebody who was blocked hits no player, also when nobody of the blockers is left.
        if (left > 0 && (pierces || !state.Cards[attacker].Is(CardMarks.WasBlocked)))
        {
            hits.Add(new Hit(attacker, ThePlayer, left));
        }
    }

    private int CountBlockers(int attacker)
    {
        int count = 0;

        foreach (MatchBlock block in state.Blocks)
        {
            count += block.Attacker == attacker ? 1 : 0;
        }

        return count;
    }

    /// <summary>How much an attacker gives a blocker before the next one gets something.</summary>
    private int GetNeededDamage(int attacker, int blocker)
    {
        int forArmor = state.Has(blocker, CardKeyword.Armored) ? 1 : 0;
        return state.Has(attacker, CardKeyword.Deadly)
            ? 1 + forArmor
            : Math.Max(1, state.GetHealthLeft(blocker) + forArmor);
    }
}
