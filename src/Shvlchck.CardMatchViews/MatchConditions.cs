// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.Effects;

namespace Shvlchck.CardMatchViews;

/// <summary>Says whether an effect or a sound belongs to something that happened.</summary>
internal sealed class MatchConditions(ShownMatch shown, EffectPlayer player, IMatchTable table)
{
    /// <summary>Finds the group of cards whose version is used, or null for the usual one.</summary>
    public static string? FindGroup(MatchUse use, in MatchEvent happened)
    {
        return use.GroupOf == MatchEffectGroup.Other ? happened.OtherPrinted?.Group : happened.Printed?.Group ?? happened.Group;
    }

    public bool Fit(MatchUse use, in MatchEvent happened)
    {
        PrintedCard? printed = happened.Printed;
        return (use.Calm is null || use.Calm == player.IsCalm)
            && (use.Side is null || use.Side == FindSide(happened.Side))
            && (use.InFight is null || use.InFight == happened.IsFromFight)
            && (use.Least is null || happened.Amount >= use.Least)
            && (use.Most is null || happened.Amount <= use.Most)
            && (use.Tokens is null || use.Tokens == IsToken(happened))
            && (use.Kinds is null || (printed is not null && use.Kinds.Contains(printed.Kind)))
            && (use.Grades is null || (printed is not null && table.GetGrade(printed) is string grade && use.Grades.Contains(grade)));
    }

    private bool IsToken(in MatchEvent happened)
    {
        return happened.Printed?.IsToken == true
            || happened.Kind == MatchEventKind.CopyMade
            || (happened.Card is int card && shown.View.GetCard(card)?.IsToken == true);
    }

    private MatchEffectSide FindSide(int? side)
    {
        return side is null ? MatchEffectSide.Nobody : side == (shown.View.Side ?? 0) ? MatchEffectSide.Own : MatchEffectSide.Other;
    }
}
