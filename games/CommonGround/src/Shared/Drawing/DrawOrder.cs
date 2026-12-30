// 261230_code
// 261230_documentation
namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>
/// Sorts what stands on the ground from the back to the front. The view is slanted, so whoever stands lower on the picture covers those
/// behind them.
/// </summary>
/// <remarks>It keeps its list from one picture to the next, so it makes no garbage once the list was full.</remarks>
internal sealed class DrawOrder
{
    private readonly List<Entry> entries = [];

    public int Count => entries.Count;

    /// <summary>Gives the kind and the number of what is drawn at a place of the order. 0 is the farthest one.</summary>
    public (StandingKind Kind, int Number) this[int index] => (entries[index].Kind, entries[index].Number);

    public void Clear()
    {
        entries.Clear();
    }

    /// <param name="kind">What it is.</param>
    /// <param name="number">Which one of its kind.</param>
    /// <param name="frontEdge">Where the lower edge of the ground is on which it stands, in tiles.</param>
    public void Add(StandingKind kind, int number, float frontEdge)
    {
        entries.Add(new Entry(kind, number, frontEdge));
    }

    public void Sort()
    {
        entries.Sort(static (first, second) =>
        {
            int byDistance = second.FrontEdge.CompareTo(first.FrontEdge);

            // Two who are equally far away need an order that stays, or they would flicker.
            return byDistance != 0 ? byDistance : (first.Kind, first.Number).CompareTo((second.Kind, second.Number));
        });
    }

    private readonly record struct Entry(StandingKind Kind, int Number, float FrontEdge);
}

/// <summary>What stands on the ground.</summary>
internal enum StandingKind
{
    /// <summary>A tile of a wall. Its number is the one of its tile.</summary>
    Wall,

    /// <summary>A tree or another thing of the map. Its number is the one of its tile.</summary>
    Thing,

    /// <summary>Somebody who fights. The corner gives them their numbers.</summary>
    Figure,
}
