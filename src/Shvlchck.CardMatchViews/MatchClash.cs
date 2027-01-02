// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardMatchViews;

/// <summary>Finds out which events belong to the same clash of a fight, so that they are shown at the same moment.</summary>
/// <remarks>
/// A match writes down one thing after the other, also where two cards hit each other at once. Here, one card rushes at its target, and both hits with
/// all that belongs to them come when it is there.
/// </remarks>
internal sealed class MatchClash(ShownMatch shown)
{
    private readonly List<(int Source, int Target)> hits = [];

    /// <summary>The card that rushes at another one now, or null. Its hits are shown when it is there.</summary>
    public int? Rusher { get; private set; }

    public void Begin(int card)
    {
        Rusher = card;
        hits.Clear();
    }

    public void End()
    {
        Rusher = null;
        hits.Clear();
    }

    /// <summary>Gives the hit of a fight to which the next event belongs, or null. Keywords come before the hit that they change.</summary>
    /// <param name="number">The number of the next event.</param>
    public MatchEvent? FindComingHit(int number)
    {
        for (; number < shown.EventCount; number++)
        {
            MatchEvent coming = shown.GetEvent(number);

            if (IsHit(coming))
            {
                return coming;
            }

            if (coming.Kind != MatchEventKind.KeywordWorked || coming.Keyword is CardKeyword.Deadly or CardKeyword.HealsPlayer)
            {
                return null;
            }
        }

        return null;
    }

    public bool IsHit(in MatchEvent happened)
    {
        return happened.IsFromFight || IsStoppedByArmor(happened);
    }

    /// <summary>Remembers a hit that is shown.</summary>
    public void Add(in MatchEvent hit)
    {
        hits.Add((hit.Other ?? -1, hit.Card ?? -1));
    }

    /// <summary>Says whether the next event belongs to this clash.</summary>
    /// <param name="next">The next event.</param>
    /// <param name="before">The keyword that did something right before, or null.</param>
    public bool Has(in MatchEvent next, CardKeyword? before)
    {
        if (next.Kind == MatchEventKind.PlayerHealed)
        {
            return before == CardKeyword.HealsPlayer;
        }

        if (next.Kind == MatchEventKind.KeywordWorked && !IsStoppedByArmor(next))
        {
            if (next.Keyword is CardKeyword.Deadly or CardKeyword.HealsPlayer)
            {
                return true;
            }

            // A second strike is a clash of its own.
            return (next.Keyword != CardKeyword.StrikesTwice || hits.Count == 0) && FindComingHit(shown.ShownCount + 1) is MatchEvent coming && HasHit(coming);
        }

        return IsHit(next) && HasHit(next);
    }

    private bool HasHit(in MatchEvent hit)
    {
        int source = hit.Other ?? -1;
        int target = hit.Card ?? -1;
        return (source == Rusher || target == Rusher)
            && (!hits.Contains((source, target)) || (hit.Kind != MatchEventKind.KeywordWorked && IsSameHitAsArmor(source, target)));
    }

    /// <summary>Armor that stops a part of a hit has an event of its own right before the damage that is left.</summary>
    private bool IsSameHitAsArmor(int source, int target)
    {
        return shown.ShownCount > 0 && shown.GetEvent(shown.ShownCount - 1) is MatchEvent last && IsStoppedByArmor(last) && last.Other == source && last.Card == target;
    }

    /// <summary>Armor can stop all damage of a hit, and then nothing else says that there was one.</summary>
    private bool IsStoppedByArmor(in MatchEvent happened)
    {
        return happened is { Kind: MatchEventKind.KeywordWorked, Keyword: CardKeyword.Armored, Other: int source } && IsFighting(source);
    }

    private bool IsFighting(int card)
    {
        if (shown.View.Attackers.Contains(card))
        {
            return true;
        }

        foreach (MatchBlock block in shown.View.Blocks)
        {
            if (block.Blocker == card)
            {
                return true;
            }
        }

        return false;
    }
}
