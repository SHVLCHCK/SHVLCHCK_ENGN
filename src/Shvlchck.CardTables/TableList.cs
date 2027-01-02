// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardViews;

namespace Shvlchck.CardTables;

/// <summary>Cards or lines through which the player scrolls. Each of them is a spot for the mouse and the keys.</summary>
/// <param name="settings">How they lie.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
/// <param name="getSpot">Gives the spot of a card or a line by its number. All of them have the same name, and numbers that go up by one.</param>
public sealed class TableList(CardGridSettings settings, int stepsPerSecond, Func<int, TableSpot> getSpot)
{
    /// <summary>How much of the height of a line is the line itself. The rest is the space to the next one.</summary>
    private const float LineShare = 0.9f;

    /// <summary>Gets how everything lies, such as to scroll.</summary>
    public CardGrid Grid { get; } = new(settings, stepsPerSecond);

    /// <summary>Gets where the list is.</summary>
    public TableArea Area { get; private set; } = new() { X = 0f, Z = 0f, Width = 1f, Height = 1f };

    /// <summary>Gets what its lines say. The places in them do not count, because <see cref="GetLine"/> gives them. A list of cards has none.</summary>
    public IReadOnlyList<TableButton> Lines { get; private set; } = [];

    /// <summary>Says where the list is now, and how long.</summary>
    /// <param name="place">Where it is.</param>
    /// <param name="count">How many cards or lines it has.</param>
    public void Arrange(TableArea place, int count)
    {
        Area = place;
        Grid.Arrange(place.Middle, place.Width, place.Height, count);
    }

    /// <summary>Says where the list is now, and gives it other lines.</summary>
    /// <param name="place">Where it is.</param>
    /// <param name="lines">The lines.</param>
    public void Arrange(TableArea place, IReadOnlyList<TableButton> lines)
    {
        Lines = lines;
        Arrange(place, lines.Count);
    }

    /// <summary>Gives the spot of a card or a line.</summary>
    /// <param name="index">Its number in the list, from 0.</param>
    /// <returns>The spot.</returns>
    public TableSpot GetSpot(int index)
    {
        return getSpot(index);
    }

    /// <summary>Gives the place of a line, which is as wide as the list.</summary>
    /// <param name="index">Its number.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    /// <returns>Where it is.</returns>
    public TableArea GetLine(int index, float blend)
    {
        return Area with { Z = Grid.GetPose(index, blend).Position.Z, Height = Grid.RowHeight * LineShare };
    }

    /// <summary>Says how much of a line is inside the list, from 0 to 1, so that it fades at the edges while it scrolls.</summary>
    /// <param name="line">The place of the line, from <see cref="GetLine"/>.</param>
    /// <returns>How much of it one sees.</returns>
    public float GetInside(TableArea line)
    {
        float top = MathF.Max(line.Z - (line.Height / 2f), Area.Z - (Area.Height / 2f));
        float bottom = MathF.Min(line.Z + (line.Height / 2f), Area.Z + (Area.Height / 2f));
        float share = Math.Clamp((bottom - top) / line.Height, 0f, 1f);
        return share * share * share;
    }

    /// <summary>Finds the card or the line at a place on the table.</summary>
    /// <param name="place">The place.</param>
    /// <returns>Its spot, or null.</returns>
    public TableSpot? Find(Vector3 place)
    {
        return Grid.Find(place) is int index ? getSpot(index) : null;
    }

    /// <summary>Says where a spot is in the list.</summary>
    /// <param name="spot">The spot.</param>
    /// <returns>Its number from 0, or null when it is none of this list.</returns>
    public int? FindIndex(TableSpot spot)
    {
        int index = spot.Number - getSpot(0).Number;
        return index >= 0 && index < Grid.Count && getSpot(index) == spot ? index : null;
    }

    /// <summary>Lists everything that one sees whole, for the keys.</summary>
    /// <returns>The spots.</returns>
    public IEnumerable<TableSpot> ListInView()
    {
        int first = Grid.FirstRow * Grid.Columns;
        int end = Math.Min(Grid.Count, first + (Grid.RowsInView * Grid.Columns));
        return Enumerable.Range(first, Math.Max(0, end - first)).Select(getSpot);
    }

    /// <summary>
    /// Goes up or down from one spot, and scrolls so that the next one can be seen. So the keys come to everything, and leave the list only at its ends.
    /// </summary>
    /// <param name="from">The spot at which the keys are.</param>
    /// <param name="up">How many rows up, or below 0 for down.</param>
    /// <returns>The next spot, or null when the keys are not in the list or leave it.</returns>
    public TableSpot? Move(TableSpot from, int up)
    {
        if (up == 0 || FindIndex(from) is not int index)
        {
            return null;
        }

        int next = index - (up * Grid.Columns);
        bool isInLastRow = index / Grid.Columns == Grid.RowCount - 1;

        if (next < 0 || (next >= Grid.Count && isInLastRow))
        {
            return null;
        }

        next = Math.Min(next, Grid.Count - 1);
        Grid.Show(next);
        return getSpot(next);
    }

    /// <summary>Turns a page, and takes the keys along when they are in this list.</summary>
    /// <param name="keys">Where the keys are, or null.</param>
    /// <param name="pages">How many pages, above 0 to later ones.</param>
    /// <returns>Where the keys are then, or null when they were not in this list.</returns>
    public TableSpot? TurnPage(TableSpot? keys, int pages)
    {
        int before = Grid.FirstRow;
        Grid.TurnPage(pages);

        if (keys is not TableSpot spot || FindIndex(spot) is not int index)
        {
            return null;
        }

        // At the end, where nothing scrolls any more, the keys still go to the last row.
        int rows = Grid.FirstRow == before ? pages * Grid.RowsInView : Grid.FirstRow - before;
        int next = Math.Clamp(index + (rows * Grid.Columns), 0, Grid.Count - 1);
        Grid.Show(next);
        return getSpot(next);
    }
}
