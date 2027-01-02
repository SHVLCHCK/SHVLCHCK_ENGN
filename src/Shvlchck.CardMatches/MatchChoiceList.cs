// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Finds what the side that chooses could do.</summary>
internal static class MatchChoiceList
{
    public static IReadOnlyList<MatchChoice> Create(MatchState state, MatchPermissions permissions)
    {
        List<MatchChoice> choices = [];
        List<MatchTarget> targets = [];

        switch (state.Phase)
        {
            case MatchPhase.FirstHand:
                choices.Add(MatchChoice.KeepHand());
                AddIfAllowed(MatchChoice.PutHandBack());
                break;
            case MatchPhase.Turn:
                AddCards();
                AddAbilities();
                AddAttacks();
                choices.Add(MatchChoice.EndTurn());
                break;
            case MatchPhase.Reaction:
                AddCards();
                choices.Add(MatchChoice.StopReacting());
                break;
            case MatchPhase.Block:
                choices.Add(MatchChoice.Block());
                AddBlocks();
                break;
            default:
                break;
        }

        return choices;

        void AddIfAllowed(MatchChoice choice)
        {
            if (permissions.Check(choice) == MatchRefusal.None)
            {
                choices.Add(choice);
            }
        }

        void AddCards()
        {
            foreach (int card in state.Table.GetCards(state.Places.GetHand(state.Chooser)))
            {
                AddWithTargets(MatchChoice.Play(card));
                AddIfAllowed(MatchChoice.PutShard(card));
            }
        }

        void AddAbilities()
        {
            for (int row = 0; row < state.Places.RowCount; row++)
            {
                foreach (int card in state.Table.GetCards(state.Places.GetRow(state.Chooser, row)))
                {
                    for (int number = 0; number < state.GetPrinted(card).Abilities.Count; number++)
                    {
                        AddWithTargets(MatchChoice.UseAbility(card, number));
                    }
                }
            }
        }

        void AddWithTargets(MatchChoice choice)
        {
            AddIfAllowed(choice);
            permissions.ListTargets(choice, targets);
            choices.AddRange(targets.Select(target => choice with { Target = target }));
        }

        void AddAttacks()
        {
            List<int> attackers = [];
            FindAttackers(state, permissions, attackers);
            choices.AddRange(attackers.Select(card => MatchChoice.Attack(card)));

            if (attackers.Count > 1)
            {
                choices.Add(MatchChoice.Attack(attackers));
            }
        }

        void AddBlocks()
        {
            List<int> blockers = [];

            foreach (int attacker in state.Attackers)
            {
                FindBlockers(state, permissions, attacker, blockers);
                choices.AddRange(blockers.Select(blocker => MatchChoice.Block(new MatchBlock(blocker, attacker))));
            }
        }
    }

    public static void FindAttackers(MatchState state, MatchPermissions permissions, List<int> found)
    {
        found.Clear();

        if (state.Phase != MatchPhase.Turn || state.Sides[state.ActiveSide].HasAttacked)
        {
            return;
        }

        for (int row = 0; row < state.Places.RowCount; row++)
        {
            foreach (int card in state.Table.GetCards(state.Places.GetRow(state.ActiveSide, row)))
            {
                if (permissions.CheckAttacker(card) == MatchRefusal.None)
                {
                    found.Add(card);
                }
            }
        }
    }

    public static void FindBlockers(MatchState state, MatchPermissions permissions, int attacker, List<int> found)
    {
        found.Clear();

        if (state.Phase != MatchPhase.Block)
        {
            return;
        }

        for (int row = 0; row < state.Places.RowCount; row++)
        {
            foreach (int card in state.Table.GetCards(state.Places.GetRow(state.OtherSide, row)))
            {
                if (permissions.CheckBlock(card, attacker) == MatchRefusal.None)
                {
                    found.Add(card);
                }
            }
        }
    }
}
