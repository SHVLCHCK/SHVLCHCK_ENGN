// 270102_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>A moment in a match at which the abilities of cards can begin.</summary>
internal enum MatchMoment
{
    /// <summary>The card came onto the table.</summary>
    Entered,

    /// <summary>The card was played and is used up. It lies in the graveyard already.</summary>
    Used,

    /// <summary>The card attacks. All attackers are named before the first one has its moment.</summary>
    Attacks,

    /// <summary>The card blocks. All blockers are named before the first one has its moment.</summary>
    Blocks,

    /// <summary>The card took damage, and may be destroyed soon.</summary>
    Damaged,

    /// <summary>The card dealt damage to the other player in a fight.</summary>
    HitPlayer,

    /// <summary>The card is destroyed or sacrificed. It is still on the table, and leaves it right after.</summary>
    Leaves,

    /// <summary>The side put a shard down.</summary>
    ShardPut,

    /// <summary>The turn of the side has begun, and it has drawn.</summary>
    TurnBegan,

    /// <summary>The turn of the side is about to end.</summary>
    TurnEnds,
}

/// <summary>An ability that has begun and waits for its turn.</summary>
/// <param name="Ability">The ability.</param>
/// <param name="Source">The card that has it.</param>
/// <param name="Side">The side that the card was on when the ability began. It may be on another side now.</param>
/// <param name="Subject">The card that set it off, or <see cref="CardIdentity.None"/>.</param>
/// <param name="Target">The target that a player chose, or <see cref="TargetNumber.None"/>.</param>
/// <param name="TargetSerial">The serial number of that target when it is a card.</param>
internal readonly record struct WaitingPower(
    PreparedAbility Ability, CardIdentity Source, int Side, CardIdentity Subject, int Target, int TargetSerial);

/// <summary>
/// Lets the abilities of cards begin, and does them one after the other. Whatever begins an ability only puts it into the queue, so nothing ever
/// happens in the middle of something else.
/// </summary>
internal sealed class MatchPowers
{
    /// <summary>Abilities that set each other off forever would never end, so a match stops them here.</summary>
    private const int MostPowersAtOnce = 5000;

    private readonly Queue<WaitingPower> waiting = [];
    private readonly MatchTable table;
    private readonly MatchState state;
    private readonly AbilityEffects effects;
    private readonly TargetChooser chooser;

    public MatchPowers(MatchTable table)
    {
        this.table = table;
        state = table.State;
        effects = new AbilityEffects(table, table.Targets);
        chooser = new TargetChooser(state);
    }

    /// <summary>Puts all abilities that begin with something into the queue.</summary>
    /// <param name="moment">What happened.</param>
    /// <param name="card">The card that it is about, or <see cref="MatchState.NoCard"/>.</param>
    /// <param name="side">The side that it is about.</param>
    /// <param name="target">The target that a player chose for a card that is played.</param>
    public void Notice(MatchMoment moment, int card, int side, int target = TargetNumber.None)
    {
        switch (moment)
        {
            case MatchMoment.Entered:
                BeginOwn(AbilityMoment.Played, card, side, target);
                BeginOfOthers(AbilityMoment.AllyEnters, card, side);
                break;
            case MatchMoment.Used:
                if (state.GetPrinted(card).KindRules.IsReaction != true)
                {
                    BeginOnTable(AbilityMoment.SpellPlayed, card, side);
                }

                BeginOwn(AbilityMoment.Played, card, side, target);
                break;
            case MatchMoment.Leaves:
                BeginOwn(AbilityMoment.Dies, card, side);
                BeginOfOthers(AbilityMoment.AllyDies, card, side);
                BeginOfOthers(AbilityMoment.EnemyDies, card, 1 - side);
                break;
            case MatchMoment.Attacks:
                BeginOwn(AbilityMoment.Attacks, card, side);
                break;
            case MatchMoment.Blocks:
                BeginOwn(AbilityMoment.Blocks, card, side);
                break;
            case MatchMoment.Damaged:
                BeginOwn(AbilityMoment.Damaged, card, side);
                break;
            case MatchMoment.HitPlayer:
                BeginOwn(AbilityMoment.HitsPlayer, card, side);
                break;
            case MatchMoment.ShardPut:
                BeginOnTable(AbilityMoment.ShardPut, MatchState.NoCard, side);
                break;
            case MatchMoment.TurnBegan:
                BeginOnTable(AbilityMoment.TurnBegins, MatchState.NoCard, side);
                break;
            default:
                BeginOnTable(AbilityMoment.TurnEnds, MatchState.NoCard, side);
                break;
        }
    }

    /// <summary>Puts an ability that a player uses into the queue.</summary>
    public void Use(PreparedAbility ability, int card, int side, int target)
    {
        Enqueue(ability, card, side, MatchState.NoCard, target);
    }

    /// <summary>Works through the queue, first in and first out. Before each ability, and at the end, whatever has no health left goes.</summary>
    public void Settle()
    {
        for (int done = 0; !state.IsOver; done++)
        {
            table.RemoveDead();

            if (state.IsOver || waiting.Count == 0)
            {
                break;
            }

            if (done >= MostPowersAtOnce)
            {
                table.Write(MatchEventKind.AbilitiesStopped, side: null);
                break;
            }

            Resolve(waiting.Dequeue());
        }

        waiting.Clear();
    }

    private void BeginOwn(AbilityMoment moment, int card, int side, int target = TargetNumber.None)
    {
        Begin(moment, card, side, card, target);
    }

    /// <summary>All cards on the table of a side, in the order of the rows.</summary>
    private void BeginOnTable(AbilityMoment moment, int subject, int side)
    {
        for (int row = 0; row < state.Places.RowCount; row++)
        {
            foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
            {
                if (card != subject)
                {
                    Begin(moment, card, side, subject);
                }
            }
        }
    }

    /// <summary>Other cards care only about those that fight.</summary>
    private void BeginOfOthers(AbilityMoment moment, int subject, int side)
    {
        if (state.IsFighter(subject))
        {
            BeginOnTable(moment, subject, side);
        }
    }

    private void Begin(AbilityMoment moment, int card, int side, int subject, int target = TargetNumber.None)
    {
        foreach (PreparedAbility ability in state.GetPrinted(card).PreparedAbilities)
        {
            if (ability.Moment == moment)
            {
                Enqueue(ability, card, side, subject, target);
            }
        }
    }

    private void Enqueue(PreparedAbility ability, int card, int side, int subject, int target)
    {
        int targetSerial = target >= 0 ? state.Cards[target].Serial : 0;
        waiting.Enqueue(new WaitingPower(ability, state.Identify(card), side, state.Identify(subject), target, targetSerial));
    }

    private void Resolve(in WaitingPower power)
    {
        PreparedAbility ability = power.Ability;
        bool worksFromAnywhere = ability.Moment is AbilityMoment.Played or AbilityMoment.Dies;

        if (!worksFromAnywhere && !(state.IsStill(power.Source) && state.IsOnTable(power.Source.Number)))
        {
            return;
        }

        if (!AbilityCounts.IsTrue(state, ability.If, state.FindSide(power.Source)))
        {
            return;
        }

        int chosen = ability.Chosen is null ? TargetNumber.None : FindChosen(power, ability.Chosen);

        if (chosen == TargetNumber.None && Array.TrueForAll(ability.Effects, static effect => effect.IsChosen))
        {
            return;
        }

        table.WriteAbility(power, chosen);
        CardIdentity chosenCard = state.Identify(Math.Max(chosen, MatchState.NoCard));

        foreach (PreparedEffect effect in ability.Effects)
        {
            if (state.IsOver)
            {
                return;
            }

            // An effect before this one can have made a token of the number that a chosen token had.
            bool isChosenThere = chosenCard.IsCard ? state.IsStill(chosenCard) : TargetNumber.IsPlayer(chosen);

            if (isChosenThere || !effect.IsChosen)
            {
                effects.Do(effect, power, chosen);
            }
        }
    }

    /// <summary>The target of the player when it is still allowed, or what the rules choose when no player did.</summary>
    private int FindChosen(in WaitingPower power, PreparedEffect effect)
    {
        int itself = state.IsStill(power.Source) ? power.Source.Number : MatchState.NoCard;
        ReadOnlySpan<int> choices = table.Targets.FindChoices(effect, power.Side, itself);

        if (power.Target == TargetNumber.None)
        {
            return choices.Length == 0 ? TargetNumber.None : chooser.Choose(effect, power.Source, power.Side, choices);
        }

        bool isSame = power.Target < 0 || state.Cards[power.Target].Serial == power.TargetSerial;
        return isSame && choices.Contains(power.Target) ? power.Target : TargetNumber.None;
    }
}
