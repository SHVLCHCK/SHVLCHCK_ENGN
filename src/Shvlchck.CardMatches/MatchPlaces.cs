// 270101_code
// 270101_documentation
using Shvlchck.Cards;

namespace Shvlchck.CardMatches;

/// <summary>The places of a match, and their numbers on its table. The places that show cards, such as <c>CardMovement</c>, need them in this order.</summary>
/// <remarks>
/// The first place is outside of the match. Tokens that nobody needs now wait there, so a picture shows nothing of it. Each side then has a
/// deck, a hand, shards, a graveyard, and a row on the table for each kind of card that stays there.
/// </remarks>
public sealed class MatchPlaces
{
    internal const int SideCount = 2;
    private const int DeckIndex = 0;
    private const int HandIndex = 1;
    private const int ShardsIndex = 2;
    private const int GraveyardIndex = 3;
    private const int FirstRowIndex = 4;

    private readonly string[] kinds;
    private readonly int[] rowOfKind;
    private readonly bool[] doRowsFight;

    internal MatchPlaces(CardRulesFile rules)
    {
        kinds = [.. rules.Kinds.Keys];
        string[] rows = [.. rules.Kinds.Where(kind => kind.Value.StaysOnTable && kind.Value.CountsAs is null).Select(kind => kind.Key)];
        rowOfKind = [.. rules.Kinds.Select(kind => Array.IndexOf(rows, kind.Value.CountsAs ?? kind.Key))];
        doRowsFight = [.. rows.Select(row => rules.Kinds[row].Fights ?? false)];
        List<CardPlace> places = [new CardPlace("outside", CardSight.Everybody)];

        for (int side = 0; side < SideCount; side++)
        {
            places.Add(new CardPlace($"deck {side}", CardSight.Nobody, side));
            places.Add(new CardPlace($"hand {side}", CardSight.Owner, side));
            places.Add(new CardPlace($"shards {side}", CardSight.Owner, side));
            places.Add(new CardPlace($"graveyard {side}", CardSight.Everybody, side));
            places.AddRange(rows.Select(row => new CardPlace($"{row} {side}", CardSight.Everybody, side)));
        }

        All = places;
    }

    /// <summary>Gets all places. The number of a place is where it is in this list.</summary>
    public IReadOnlyList<CardPlace> All { get; }

    /// <summary>Gets the place for tokens that nobody needs now.</summary>
    public int Outside => 0;

    internal int RowCount => doRowsFight.Length;

    /// <summary>Gets the deck of a side.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <returns>The number of the place.</returns>
    public int GetDeck(int side)
    {
        return GetPlace(side, DeckIndex);
    }

    /// <summary>Gets the hand of a side.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <returns>The number of the place.</returns>
    public int GetHand(int side)
    {
        return GetPlace(side, HandIndex);
    }

    /// <summary>Gets the shards of a side.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <returns>The number of the place.</returns>
    public int GetShards(int side)
    {
        return GetPlace(side, ShardsIndex);
    }

    /// <summary>Gets where the cards of a side go that were used, destroyed or put away.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <returns>The number of the place.</returns>
    public int GetGraveyard(int side)
    {
        return GetPlace(side, GraveyardIndex);
    }

    /// <summary>Gets the row on the table for a kind of card.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <param name="kind">The name of the kind. One that counts as another kind lies in the row of that one.</param>
    /// <returns>The number of the place.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such kind, or when it does not stay on the table.</exception>
    public int GetRow(int side, string kind)
    {
        int number = Array.IndexOf(kinds, kind);
        return number >= 0 && rowOfKind[number] >= 0
            ? GetRow(side, rowOfKind[number])
            : throw new ArgumentException(
                $"There is no kind '{kind}' that stays on the table. The kinds are {CardMistakes.ListNames(kinds.Where((_, index) => rowOfKind[index] >= 0))}.",
                nameof(kind));
    }

    internal int GetRow(int side, int row)
    {
        return GetPlace(side, FirstRowIndex + row);
    }

    internal int GetRowOfKind(int side, int kindNumber)
    {
        return GetRow(side, rowOfKind[kindNumber]);
    }

    internal string GetKindName(int kindNumber)
    {
        return kinds[kindNumber];
    }

    internal bool DoesRowFight(int row)
    {
        return doRowsFight[row];
    }

    /// <summary>The row of a place on the table, or -1 for any other place.</summary>
    internal int FindRow(int place)
    {
        return place == Outside ? -1 : Math.Max(-1, ((place - 1) % (FirstRowIndex + RowCount)) - FirstRowIndex);
    }

    private int GetPlace(int side, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(side);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(side, SideCount);
        return 1 + (side * (FirstRowIndex + RowCount)) + index;
    }
}
