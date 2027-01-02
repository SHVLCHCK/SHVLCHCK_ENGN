// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>
/// Says what cards and targets are worth to one side, and counts what abilities ask for, by the same rules with which the match chooses for
/// abilities that begin by themselves. A computer player builds on it. Like its <see cref="MatchView"/>, it never gives a hidden card away.
/// </summary>
public sealed class MatchJudge
{
    private readonly MatchState state;
    private readonly int? side;
    private readonly TargetChooser targets;

    internal MatchJudge(MatchState state, int? side)
    {
        this.state = state;
        this.side = side;
        targets = new TargetChooser(state);
    }

    /// <summary>Says what a card on the table is worth to its side now, by <see cref="CardRulesFile.Worth"/>.</summary>
    /// <param name="card">The number of the card.</param>
    /// <returns>The points. Only how they compare to those of other cards means something.</returns>
    /// <exception cref="ArgumentException">Thrown when the card is not on the table.</exception>
    public double GetWorth(int card)
    {
        ThrowIfNotOnTable(card, nameof(card));
        return targets.GetWorth(card);
    }

    /// <summary>Says how good a target is for an effect, from the side that looks. Below 0, the effect would do harm to this side.</summary>
    /// <param name="card">The number of the card with the effect, which is on the table or in the own hand.</param>
    /// <param name="ability">The place of the ability in <see cref="PrintedCard.Abilities"/>, from 0.</param>
    /// <param name="effect">The place of the effect in the ability, from 0.</param>
    /// <param name="target">A card on the table, or a player. Whether the effect is allowed to have it does not matter.</param>
    /// <returns>The points. Only how they compare to those of other targets and to <see cref="GetWorth"/> means something.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the view belongs to somebody who only watches.</exception>
    /// <exception cref="ArgumentException">Thrown when the side cannot see the card, or when the target is not on the table.</exception>
    public double GetPoints(int card, int ability, int effect, MatchTarget target)
    {
        if (side is not int own)
        {
            throw new InvalidOperationException("This view belongs to somebody who only watches, and has no side for which a target could be good.");
        }

        if (!IsCard(card) || !state.Table.CanSee(card, own) || state.FindSide(card) is null)
        {
            throw new ArgumentException($"Side {own} cannot see a card with the number {card} in this match.", nameof(card));
        }

        if (target.Card is int targetCard)
        {
            ThrowIfNotOnTable(targetCard, nameof(target));
        }

        PreparedEffect prepared = state.GetPrinted(card).PreparedAbilities[ability].Effects[effect];
        return targets.GetPoints(prepared, state.Identify(card), own, TargetNumber.Read(target));
    }

    /// <summary>Says whether a condition is true now for a card on a side.</summary>
    /// <param name="condition">The condition, or null, which is always true.</param>
    /// <param name="ofSide">The side of the card, 0 or 1.</param>
    public bool IsTrue(AbilityCondition? condition, int ofSide)
    {
        return AbilityCounts.IsTrue(state, condition, ofSide);
    }

    /// <summary>Counts how often an amount counts now for a card on a side.</summary>
    /// <param name="what">What is counted, or null, which is always 1.</param>
    /// <param name="ofSide">The side of the card, 0 or 1.</param>
    public int Count(AbilityCount? what, int ofSide)
    {
        return AbilityCounts.Count(state, what, ofSide);
    }

    /// <summary>Counts how many more cards like one could come onto the table of a side.</summary>
    /// <param name="printed">What is printed on the card.</param>
    /// <param name="ofSide">The side, 0 or 1.</param>
    /// <returns>The number, or null when there is always room, also because the oldest one would leave.</returns>
    public int? CountRoom(PrintedCard printed, int ofSide)
    {
        ArgumentNullException.ThrowIfNull(printed);
        return TableRoom.Count(state, printed, ofSide);
    }

    /// <summary>Finds the card that would leave the table to make room, when a side plays another one.</summary>
    /// <param name="printed">What is printed on the card that is played.</param>
    /// <param name="ofSide">The side, 0 or 1.</param>
    /// <returns>The number of the card, or null when none would leave.</returns>
    public int? FindLeaving(PrintedCard printed, int ofSide)
    {
        ArgumentNullException.ThrowIfNull(printed);
        return printed.KindRules.StaysOnTable ? TableRoom.FindLeaving(state, printed, ofSide) : null;
    }

    private void ThrowIfNotOnTable(int card, string name)
    {
        if (!IsCard(card) || !state.IsOnTable(card))
        {
            throw new ArgumentException($"No card with the number {card} is on the table now.", name);
        }
    }

    private bool IsCard(int card)
    {
        return card >= 0 && card < state.Cards.Length;
    }
}
