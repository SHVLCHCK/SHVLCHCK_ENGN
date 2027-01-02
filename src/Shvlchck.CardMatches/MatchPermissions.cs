// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches;

/// <summary>Says what the side that chooses can do now, and why it cannot do something.</summary>
internal sealed class MatchPermissions(MatchTable table)
{
    /// <summary>
    /// How many cards and abilities a side can use in one turn. Without a limit, an ability whose price comes back from another card would let a
    /// computer player go on forever.
    /// </summary>
    public const int MostThingsDone = 100;

    private readonly MatchState state = table.State;
    private readonly bool[] isChosen = new bool[table.State.Cards.Length];

    private CardRulesFile Rules => state.Catalog.Rules;

    public MatchRefusal Check(MatchChoice choice)
    {
        if (state.IsOver)
        {
            return MatchRefusal.MatchIsOver;
        }

        int card = choice.Card ?? MatchState.NoCard;
        return choice.Kind switch
        {
            MatchChoiceKind.KeepHand => AllowIn(MatchPhase.FirstHand),
            MatchChoiceKind.PutHandBack => AllowIn(MatchPhase.FirstHand, CanPutHandBack(state.Chooser) ? MatchRefusal.None : MatchRefusal.CannotPutBackAgain),
            MatchChoiceKind.PutShard => AllowIn(MatchPhase.Turn, CheckShard(card)),
            MatchChoiceKind.Play => CheckPlay(card, TargetNumber.Read(choice.Target)),
            MatchChoiceKind.UseAbility => AllowIn(MatchPhase.Turn, CheckAbility(card, choice.Ability ?? -1, TargetNumber.Read(choice.Target))),
            MatchChoiceKind.Attack => AllowIn(MatchPhase.Turn, CheckAttackers(choice.Attackers ?? [])),
            MatchChoiceKind.StopReacting => AllowIn(MatchPhase.Reaction),
            MatchChoiceKind.Block => AllowIn(MatchPhase.Block, CheckBlocks(choice.Blocks ?? [])),
            MatchChoiceKind.EndTurn => AllowIn(MatchPhase.Turn),
            _ => MatchRefusal.NotNow,
        };
    }

    /// <summary>Lists the targets for playing a card or using an ability, when it needs one and nothing else speaks against it.</summary>
    public void ListTargets(MatchChoice choice, List<MatchTarget> found)
    {
        found.Clear();

        if (Check(choice with { Target = null }) != MatchRefusal.NeedsTarget)
        {
            return;
        }

        PrintedCard printed = state.GetPrinted(choice.Card!.Value);
        PreparedEffect chosen = choice.Kind == MatchChoiceKind.Play ? printed.ChosenWhenPlayed! : printed.PreparedAbilities[choice.Ability!.Value].Chosen!;

        foreach (int target in table.Targets.FindChoices(chosen, state.Chooser, choice.Card.Value))
        {
            found.Add(TargetNumber.Show(target)!.Value);
        }
    }

    public bool CanPutHandBack(int side)
    {
        return state.Sides[side].HandsPutBack < (Rules.Hand.TimesPutBack ?? 0);
    }

    /// <summary>Says whether the side that is attacked could play a reaction now.</summary>
    public bool CanReact()
    {
        foreach (int card in state.Table.GetCards(state.Places.GetHand(state.OtherSide)))
        {
            if (state.GetPrinted(card).KindRules.IsReaction == true && CheckPriceAndRoom(card, state.OtherSide) == MatchRefusal.None
                && HasNeededTarget(state.GetPrinted(card), state.OtherSide))
            {
                return true;
            }
        }

        return false;
    }

    public bool CanAnybodyBlock()
    {
        foreach (int attacker in state.Attackers)
        {
            for (int row = 0; row < state.Places.RowCount; row++)
            {
                foreach (int blocker in state.Table.GetCards(state.Places.GetRow(state.OtherSide, row)))
                {
                    if (CheckBlock(blocker, attacker) == MatchRefusal.None)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public MatchRefusal CheckAttacker(int card)
    {
        if (!IsOnRowOf(card, state.ActiveSide))
        {
            return MatchRefusal.NotOnOwnTable;
        }

        ref CardState attacker = ref state.Cards[card];
        return !state.IsFighter(card) ? MatchRefusal.DoesNotFight
            : attacker.Is(CardMarks.IsFrozen) ? MatchRefusal.IsFrozen
            : attacker.Is(CardMarks.IsExhausted) ? MatchRefusal.IsExhausted
            : attacker.EnteredTurn == state.Turn && !state.Has(card, CardKeyword.AttacksAtOnce) ? MatchRefusal.CameThisTurn
            : state.GetAttack(card) == 0 ? MatchRefusal.HasNoAttack
            : MatchRefusal.None;
    }

    public MatchRefusal CheckBlock(int blocker, int attacker)
    {
        return !IsOnRowOf(blocker, state.OtherSide) ? MatchRefusal.NotOnOwnTable
            : !state.IsFighter(blocker) ? MatchRefusal.DoesNotFight
            : state.Cards[blocker].Is(CardMarks.IsExhausted) ? MatchRefusal.IsExhausted
            : !state.Attackers.Contains(attacker) ? MatchRefusal.DoesNotAttack
            : CheckBlock(state.GetKeywords(blocker), state.GetKeywords(attacker));
    }

    /// <summary>Says whether the keywords of two cards let one block the other.</summary>
    public static MatchRefusal CheckBlock(KeywordSet blocker, KeywordSet attacker)
    {
        return attacker.Contains(CardKeyword.CannotBeBlocked) ? MatchRefusal.CannotBeBlocked
            : attacker.Contains(CardKeyword.Flies) && !blocker.Contains(CardKeyword.Flies) && !blocker.Contains(CardKeyword.BlocksFlying)
                ? MatchRefusal.AttackerFlies
            : MatchRefusal.None;
    }

    private MatchRefusal AllowIn(MatchPhase phase, MatchRefusal otherwise = MatchRefusal.None)
    {
        return state.Phase == phase ? otherwise : MatchRefusal.NotNow;
    }

    private MatchRefusal CheckShard(int card)
    {
        int side = state.Chooser;
        return Rules.Shards is not ShardRules shards ? MatchRefusal.NoShardsInRules
            : state.Sides[side].ShardsPut >= shards.InEachTurn ? MatchRefusal.ShardPutAlready
            : state.Table.Count(state.Places.GetShards(side)) >= shards.Most ? MatchRefusal.ShardsAreFull
            : !IsInHandOf(card, side) ? MatchRefusal.NotInHand
            : MatchRefusal.None;
    }

    private MatchRefusal CheckPlay(int card, int target)
    {
        int side = state.Chooser;

        if (state.Phase is not (MatchPhase.Turn or MatchPhase.Reaction))
        {
            return MatchRefusal.NotNow;
        }

        // Somebody who asks for a card in another hand must not learn anything about it, so this comes first.
        if (!IsInHandOf(card, side))
        {
            return MatchRefusal.NotInHand;
        }

        bool isReaction = state.GetPrinted(card).KindRules.IsReaction ?? false;
        bool isOwnTurn = state.Phase == MatchPhase.Turn;
        MatchRefusal refusal = isReaction && isOwnTurn ? MatchRefusal.OnlyWhenAttacked
            : !isReaction && !isOwnTurn ? MatchRefusal.OnlyInOwnTurn
            : isOwnTurn && state.Sides[side].CardsPlayed >= Rules.Turns.MostCardsPlayed ? MatchRefusal.PlayedEnoughCards
            : CheckPriceAndRoom(card, side);
        return refusal == MatchRefusal.None ? CheckTargetOfCard(card, side, target) : refusal;
    }

    /// <summary>A card can be played when nobody is there whom it could have as a target. Only one that needs an attacker cannot.</summary>
    private MatchRefusal CheckTargetOfCard(int card, int side, int target)
    {
        PrintedCard printed = state.GetPrinted(card);
        return !HasNeededTarget(printed, side) ? MatchRefusal.NoTarget
            : printed.ChosenWhenPlayed is not PreparedEffect chosen || table.Targets.FindChoices(chosen, side).Length == 0
                ? target == TargetNumber.None ? MatchRefusal.None : MatchRefusal.CannotBeTarget
            : CheckTarget(chosen, card, side, target);
    }

    private bool HasNeededTarget(PrintedCard printed, int side)
    {
        return printed.ChosenWhenPlayed is not { Target: TargetGroup.ChosenAttacker } chosen || table.Targets.FindChoices(chosen, side).Length > 0;
    }

    private MatchRefusal CheckTarget(PreparedEffect chosen, int card, int side, int target)
    {
        return target == TargetNumber.None ? MatchRefusal.NeedsTarget
            : table.Targets.FindChoices(chosen, side, card).Contains(target) ? MatchRefusal.None
            : MatchRefusal.CannotBeTarget;
    }

    private MatchRefusal CheckAbility(int card, int number, int target)
    {
        int side = state.ActiveSide;

        if (!IsOnRowOf(card, side))
        {
            return MatchRefusal.NotOnOwnTable;
        }

        PreparedAbility[] abilities = state.GetPrinted(card).PreparedAbilities;

        if (number < 0 || number >= abilities.Length || abilities[number].Use is not UsedAbility use)
        {
            return MatchRefusal.NoSuchAbility;
        }

        MatchRefusal refusal = CheckUse(card, abilities[number], use, side);
        return refusal != MatchRefusal.None ? refusal
            : abilities[number].Chosen is not PreparedEffect chosen ? target == TargetNumber.None ? MatchRefusal.None : MatchRefusal.CannotBeTarget
            : table.Targets.FindChoices(chosen, side, card).Length == 0 ? MatchRefusal.NoTarget
            : CheckTarget(chosen, card, side, target);
    }

    private MatchRefusal CheckUse(int card, PreparedAbility ability, UsedAbility use, int side)
    {
        ref CardState user = ref state.Cards[card];
        bool isNew = state.IsFighter(card) && user.EnteredTurn == state.Turn && !state.Has(card, CardKeyword.AttacksAtOnce);
        return HasDoneEnough(side) ? MatchRefusal.DidEnoughThisTurn
            : !AbilityCounts.IsTrue(state, ability.If, side) ? MatchRefusal.ConditionNotMet
            : use.Exhausts == true && user.Is(CardMarks.IsExhausted) ? MatchRefusal.IsExhausted
            : use.Exhausts == true && isNew ? MatchRefusal.CameThisTurn
            : use.OncePerTurn == true && user.Is(CardMarks.HasUsedAbility) ? MatchRefusal.UsedThisTurn
            : state.CountReadyShards(side) < (use.Shards ?? 0) ? MatchRefusal.TooFewShards
            : MatchRefusal.None;
    }

    private MatchRefusal CheckPriceAndRoom(int card, int side)
    {
        PrintedCard printed = state.GetPrinted(card);
        int needed = printed.NeededShardsOfGroup;
        return HasDoneEnough(side) ? MatchRefusal.DidEnoughThisTurn
            : needed > 0 && state.CountShardsOfGroup(side, printed.Group) < needed ? MatchRefusal.TooFewShardsOfGroup
            : state.CountReadyShards(side) < state.GetCost(card) ? MatchRefusal.TooFewShards
            : printed.KindRules.StaysOnTable && !table.HasRoom(printed, side) ? MatchRefusal.NoRoomOnTable
            : MatchRefusal.None;
    }

    private bool HasDoneEnough(int side)
    {
        return state.Sides[side].ThingsDone >= MostThingsDone;
    }

    private MatchRefusal CheckAttackers(IReadOnlyList<int> attackers)
    {
        if (state.Sides[state.ActiveSide].HasAttacked)
        {
            return MatchRefusal.AttackedAlready;
        }

        isChosen.AsSpan().Clear();

        for (int index = 0; index < attackers.Count; index++)
        {
            int card = attackers[index];
            MatchRefusal refusal = CheckAttacker(card);

            if (refusal != MatchRefusal.None)
            {
                return refusal;
            }

            if (isChosen[card])
            {
                return MatchRefusal.ChosenTwice;
            }

            isChosen[card] = true;
        }

        return MatchRefusal.None;
    }

    private MatchRefusal CheckBlocks(IReadOnlyList<MatchBlock> blocks)
    {
        isChosen.AsSpan().Clear();

        for (int index = 0; index < blocks.Count; index++)
        {
            MatchBlock block = blocks[index];
            MatchRefusal refusal = CheckBlock(block.Blocker, block.Attacker);

            if (refusal != MatchRefusal.None)
            {
                return refusal;
            }

            if (isChosen[block.Blocker])
            {
                return MatchRefusal.ChosenTwice;
            }

            isChosen[block.Blocker] = true;
        }

        return MatchRefusal.None;
    }

    private bool IsInHandOf(int card, int side)
    {
        return IsCard(card) && state.Table.FindPlace(card) == state.Places.GetHand(side);
    }

    private bool IsOnRowOf(int card, int side)
    {
        return IsCard(card) && state.IsOnTable(card) && state.FindSide(card) == side;
    }

    private bool IsCard(int card)
    {
        return card >= 0 && card < state.Cards.Length;
    }
}
