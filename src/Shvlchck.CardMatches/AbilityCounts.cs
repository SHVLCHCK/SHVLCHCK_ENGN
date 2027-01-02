// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Counts what abilities ask for, and says whether a condition is true. Everybody can see all of these numbers.</summary>
internal static class AbilityCounts
{
    /// <summary>Says whether a condition is true for a card on a side.</summary>
    public static bool IsTrue(MatchState state, AbilityCondition? condition, int side)
    {
        if (condition is null)
        {
            return true;
        }

        if (condition.IsOwnTurn is bool isOwnTurn && isOwnTurn != (state.ActiveSide == side))
        {
            return false;
        }

        if (condition.Count is not AbilityCount what)
        {
            return true;
        }

        int count = Count(state, what, side);
        return !(count < condition.AtLeast) && !(count > condition.AtMost);
    }

    /// <summary>How often an amount counts. Without anything to count, it is once.</summary>
    public static int Count(MatchState state, AbilityCount? what, int side)
    {
        return what switch
        {
            null => 1,
            AbilityCount.Allies => CountFighters(state, side),
            AbilityCount.Enemies => CountFighters(state, 1 - side),
            AbilityCount.CardsInHand => state.Table.Count(state.Places.GetHand(side)),
            AbilityCount.CardsInGraveyard => state.Table.Count(state.Places.GetGraveyard(side)),
            AbilityCount.Shards => state.Table.Count(state.Places.GetShards(side)),
            AbilityCount.Life => state.Sides[side].Life,
            _ => throw new InvalidOperationException($"A match cannot count {what}."),
        };
    }

    private static int CountFighters(MatchState state, int side)
    {
        int count = 0;

        for (int row = 0; row < state.Places.RowCount; row++)
        {
            count += state.Places.DoesRowFight(row) ? state.Table.Count(state.Places.GetRow(side, row)) : 0;
        }

        return count;
    }
}
