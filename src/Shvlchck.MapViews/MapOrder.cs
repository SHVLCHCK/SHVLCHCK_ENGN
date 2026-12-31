// 261230_code
// 261230_documentation
namespace Shvlchck.MapViews;

/// <summary>What stands on the ground of a map that is seen from above.</summary>
public enum StandingKind
{
    /// <summary>A tile of a wall, which <see cref="MapGround"/> draws.</summary>
    Wall,

    /// <summary>A tree or another thing of the map, which <see cref="MapGround"/> draws.</summary>
    Thing,

    /// <summary>Somebody or something that the game draws. The game gives them their numbers.</summary>
    Figure,
}

/// <summary>Something that stands on the ground.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Number">Which one of its kind. For walls and things it is the number of the tile.</param>
public readonly record struct Standing(StandingKind Kind, int Number);

/// <summary>
/// Sorts what stands on the ground from the back to the front. The view is slanted, so whoever stands lower on the picture covers those
/// behind them.
/// </summary>
/// <remarks>It keeps its list from one picture to the next, so it makes no garbage once the list was full.</remarks>
/// <example>
/// <code>
/// order.Clear();
/// ground.Draw(frame, TilesInView.Find(view, frame.ScreenSize), order);
/// order.AddFigure(0, feet.Y);
/// order.Sort();
///
/// for (int index = 0; index &lt; order.Count; index++)
/// {
///     if (!ground.DrawStanding(frame, order[index]))
///     {
///         hero.Draw(frame, motion, feet, frame.Blend);
///     }
/// }
/// </code>
/// </example>
public sealed class MapOrder
{
    private readonly List<Entry> entries = [];

    /// <summary>Gets how many there are.</summary>
    public int Count => entries.Count;

    /// <summary>Gets what is drawn at a place of the order. 0 is the farthest one.</summary>
    /// <param name="index">The place in the order.</param>
    public Standing this[int index] => entries[index].Standing;

    /// <summary>Forgets everything, before the next picture.</summary>
    public void Clear()
    {
        entries.Clear();
    }

    /// <summary>Adds somebody or something that the game draws.</summary>
    /// <param name="number">A number by which the game knows it again. Each one needs its own.</param>
    /// <param name="frontEdge">Where the lower edge of the ground is on which it stands, in tiles, such as the height of the feet.</param>
    public void AddFigure(int number, float frontEdge)
    {
        Add(new Standing(StandingKind.Figure, number), frontEdge);
    }

    /// <summary>Sorts everything. Call it after the last one was added.</summary>
    public void Sort()
    {
        entries.Sort(static (first, second) =>
        {
            int byDistance = second.FrontEdge.CompareTo(first.FrontEdge);

            // Two who are equally far away need an order that stays, or they would flicker.
            return byDistance != 0 ? byDistance
                : (first.Standing.Kind, first.Standing.Number).CompareTo((second.Standing.Kind, second.Standing.Number));
        });
    }

    internal void Add(Standing standing, float frontEdge)
    {
        entries.Add(new Entry(standing, frontEdge));
    }

    private readonly record struct Entry(Standing Standing, float FrontEdge);
}
