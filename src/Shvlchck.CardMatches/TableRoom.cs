// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Finds out how much room the table of a side has for a kind of card, and who leaves for one more.</summary>
internal static class TableRoom
{
    /// <summary>How many more cards like one could come, or null when there is always room, also because the oldest one leaves.</summary>
    public static int? Count(MatchState state, PrintedCard printed, int side)
    {
        int? ofKind = printed.KindRules.Most - CountKind(state, side, printed.KindNumber);

        if (ofKind <= 0)
        {
            // The one that leaves makes room in the whole row too.
            return printed.KindRules.DoesOldestLeave ? null : 0;
        }

        ofKind = printed.KindRules.DoesOldestLeave ? null : ofKind;

        if (GetRowRules(state, printed) is not CardKindRules { DoesOldestLeave: false, Most: int most })
        {
            return ofKind;
        }

        int inRow = Math.Max(0, most - state.Table.Count(state.Places.GetRowOfKind(side, printed.KindNumber)));
        return Math.Min(ofKind ?? inRow, inRow);
    }

    /// <summary>The next card that has to leave before one more can come, or null when there is room.</summary>
    public static int? FindLeaving(MatchState state, PrintedCard printed, int side)
    {
        int row = state.Places.GetRowOfKind(side, printed.KindNumber);

        if (printed.KindRules.DoesOldestLeave && CountKind(state, side, printed.KindNumber) >= printed.KindRules.Most)
        {
            bool isWholeRow = printed.KindRules.CountsAs is null;
            return FindOldest(state, row, isWholeRow ? null : printed.KindNumber);
        }

        return GetRowRules(state, printed) is { DoesOldestLeave: true } rules && state.Table.Count(row) >= rules.Most
            ? FindOldest(state, row, kindNumber: null)
            : null;
    }

    /// <summary>The rules of the kind among whose cards this one lies too, or null when it lies among its own.</summary>
    private static CardKindRules? GetRowRules(MatchState state, PrintedCard printed)
    {
        return printed.KindRules.CountsAs is string row ? state.Catalog.Rules.Kinds[row] : null;
    }

    private static int CountKind(MatchState state, int side, int kindNumber)
    {
        int count = 0;

        // What counts as another kind also counts for that one.
        bool isWholeRow = state.Catalog.Rules.Kinds[state.Places.GetKindName(kindNumber)].CountsAs is null;

        foreach (int card in state.Table.GetCards(state.Places.GetRowOfKind(side, kindNumber)))
        {
            count += isWholeRow || state.GetPrinted(card).KindNumber == kindNumber ? 1 : 0;
        }

        return count;
    }

    /// <summary>The cards of a row lie in the order in which they came.</summary>
    private static int? FindOldest(MatchState state, int row, int? kindNumber)
    {
        foreach (int card in state.Table.GetCards(row))
        {
            if (kindNumber is null || state.GetPrinted(card).KindNumber == kindNumber)
            {
                return card;
            }
        }

        return null;
    }
}
