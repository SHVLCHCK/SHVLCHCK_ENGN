// 270102_code
// 270102_documentation
using System.Globalization;
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardTables;

/// <summary>Finds what the table says in its file, and fills in names and numbers.</summary>
internal sealed class MatchWords(CardTableFile file)
{
    public TableTexts Texts => file.Texts;

    /// <summary>Gives what a button says, or null for one that the file leaves out.</summary>
    public string? FindButton(string button)
    {
        return file.Buttons.GetValueOrDefault(button);
    }

    public string GetButton(string button)
    {
        return file.Buttons[button];
    }

    public string GetRefusal(MatchRefusal refusal)
    {
        return file.Refusals[CardTableCheck.WriteName(refusal)];
    }

    /// <summary>Says why the match ended.</summary>
    public string DescribeEnd(MatchView view)
    {
        TableEventText text = file.Ends[CardTableCheck.WriteName(view.End)];
        string result = view.Winner is not int winner ? Texts.Draw : winner == view.Side ? Texts.Won : Texts.Lost;
        return view.Winner is null || view.End == MatchEnd.None ? result : $"{result} {(view.Winner == view.Side ? text.Other : text.Own)}";
    }

    /// <summary>Says what happened, or gives null for an event about which the file says nothing.</summary>
    public string? Describe(in MatchEvent happened, MatchView view)
    {
        if (!file.Events.TryGetValue(CardTableCheck.WriteName(happened.Kind), out TableEventText? text))
        {
            return null;
        }

        int side = happened.Side ?? (happened.Card is int card && view.GetCard(card) is MatchCard known ? known.Side : view.ActiveSide);
        string target = happened.Target is MatchTarget chosen ? NameTarget(chosen, view) : happened.OtherPrinted?.Title ?? Texts.HiddenCard;
        return (side == view.Side ? text.Own : text.Other).Fill(
            ("card", happened.Printed?.Title ?? Texts.HiddenCard),
            ("target", target),
            ("other", happened.OtherPrinted?.Title ?? Texts.HiddenCard),
            ("amount", happened.Amount.ToString(CultureInfo.InvariantCulture)));
    }

    private string NameTarget(MatchTarget target, MatchView view)
    {
        return target.Player is int side ? side == view.Side ? Texts.You : Texts.Enemy
            : target.Card is int card && view.GetCard(card) is MatchCard known ? known.Printed.Title
            : Texts.HiddenCard;
    }
}
