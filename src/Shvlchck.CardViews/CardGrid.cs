// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews;

/// <summary>
/// Any number of cards in rows, of which one sees a part and scrolls through the rest, such as all cards of a game. With one column it is a list.
/// </summary>
/// <remarks>
/// Like a <see cref="CardSpread"/>, it lies flat on a table: X goes to the right, and Z comes toward the player. It knows numbers from 0 and no
/// cards, and it draws nothing. It always stops with a whole row at its upper edge. Only the cards from <see cref="FirstShown"/> on need to be
/// drawn, so a thousand cards cost as much as those in the picture. Call <see cref="Step"/> in every step. It makes no garbage.
/// </remarks>
public sealed class CardGrid
{
    /// <summary>Part of a row that may stick out and still count as visible, so that rounding never hides a row that fits exactly.</summary>
    private const float Tolerance = 0.001f;

    private readonly CardGridSettings settings;
    private readonly SmoothedValue scroll;
    private Vector3 middle;
    private Vector2 size;
    private float valueBefore;
    private float waitingScroll;

    /// <summary>Makes a grid without cards. Call <see cref="Arrange"/> next.</summary>
    /// <param name="settings">How the cards lie.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentException">Thrown when a setting is outside of its limits.</exception>
    public CardGrid(CardGridSettings settings, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.ThrowIfWrong();
        this.settings = settings;
        scroll = new SmoothedValue(settings.SecondsBehind, stepsPerSecond);
    }

    /// <summary>Gets how many cards there are.</summary>
    public int Count { get; private set; }

    /// <summary>Gets how many cards are beside each other. It is at least 1.</summary>
    public int Columns { get; private set; } = 1;

    /// <summary>Gets how many rows there are.</summary>
    public int RowCount => (Count + Columns - 1) / Columns;

    /// <summary>Gets how many whole rows one sees at once. It is at least 1.</summary>
    public int RowsInView { get; private set; } = 1;

    /// <summary>Gets the first row that one sees when the cards lie still, from 0.</summary>
    public int FirstRow { get; private set; }

    /// <summary>Gets the highest <see cref="FirstRow"/>, with which one sees the last card. It is 0 when all rows fit.</summary>
    public int LastFirstRow => Math.Max(0, RowCount - RowsInView);

    /// <summary>Gets how large the cards are, compared with their usual size.</summary>
    public float Scale { get; private set; }

    /// <summary>Gets how far apart two cards beside each other are, in units.</summary>
    public float ColumnWidth { get; private set; }

    /// <summary>Gets how far apart two cards below each other are, in units.</summary>
    public float RowHeight { get; private set; }

    /// <summary>Gets or sets whether the cards jump to their places, for players who chose calm pictures.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Gets whether the cards are still on their way.</summary>
    public bool IsMoving => MathF.Abs(scroll.Value - FirstRow) > Tolerance;

    /// <summary>Gets the number of the first card that can be seen now, also only a part of it.</summary>
    public int FirstShown => Math.Clamp((int)MathF.Floor(Math.Min(scroll.Value, valueBefore) + Tolerance), 0, RowCount) * Columns;

    /// <summary>Gets how many cards can be seen now from <see cref="FirstShown"/> on.</summary>
    public int ShownCount
    {
        get
        {
            int end = (int)MathF.Ceiling(Math.Max(scroll.Value, valueBefore) + (RowHeight > 0f ? size.Y / RowHeight : 0f) - Tolerance);
            return Math.Clamp(end * Columns, FirstShown, Math.Max(FirstShown, Count)) - FirstShown;
        }
    }

    /// <summary>
    /// Says where the grid is and how many cards it has. It can be called in every step: when the window gets another shape, the cards get other
    /// columns, and the first one that was visible still is.
    /// </summary>
    /// <param name="place">The middle of the area.</param>
    /// <param name="width">The width of the area, in units.</param>
    /// <param name="height">The height of the area, in units.</param>
    /// <param name="count">How many cards there are.</param>
    public void Arrange(Vector3 place, float width, float height, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        NumberCheck.ThrowIfNotAboveZero(width, nameof(width));
        NumberCheck.ThrowIfNotAboveZero(height, nameof(height));
        int firstCard = FirstRow * Columns;
        int fitting = Math.Max(1, (int)((width / settings.ColumnWidth) + Tolerance));
        Columns = Math.Min(fitting, settings.MostColumns ?? fitting);

        // The cards grow until they fill the width. With a limit for the columns they do not, so that the lines of a list keep their height.
        float growth = Math.Min(width / (Columns * settings.ColumnWidth), settings.MostColumns is null ? float.MaxValue : 1f);
        (Scale, ColumnWidth, RowHeight) = (settings.Scale * growth, settings.ColumnWidth * growth, settings.RowHeight * growth);
        (middle, size) = (place, new Vector2(width, height));
        RowsInView = Math.Max(1, (int)((height / RowHeight) + Tolerance));
        Count = count;
        int row = Math.Clamp(firstCard / Columns, 0, LastFirstRow);

        if (row != FirstRow)
        {
            FirstRow = row;
            Finish();
        }
    }

    /// <summary>Scrolls by some rows. Parts of a row add up, as a wheel or a touchpad gives them.</summary>
    /// <param name="rows">How many rows, above 0 to later cards.</param>
    public void Scroll(float rows)
    {
        NumberCheck.ThrowIfNotFinite(rows, nameof(rows));

        // A new direction counts at once, without what was left from the other one.
        waitingScroll = waitingScroll * rows < 0f ? rows : waitingScroll + rows;
        int whole = (int)waitingScroll;
        waitingScroll -= whole;
        GoTo(FirstRow + whole);
    }

    /// <summary>Scrolls by as many rows as one sees at once.</summary>
    /// <param name="pages">How many pages, above 0 to later cards.</param>
    public void TurnPage(int pages)
    {
        GoTo(FirstRow + (pages * RowsInView));
    }

    /// <summary>Scrolls just so far that one sees the whole card, such as because the keys went there.</summary>
    /// <param name="index">The number of the card.</param>
    public void Show(int index)
    {
        ThrowIfNotThere(index);
        int row = index / Columns;
        GoTo(row < FirstRow ? row : Math.Max(FirstRow, row - RowsInView + 1));
    }

    /// <summary>Goes back to the first card, such as after the player looked for other ones.</summary>
    public void GoToStart()
    {
        GoTo(0);
        Finish();
    }

    /// <summary>Puts all cards where they belong at once.</summary>
    public void Finish()
    {
        scroll.JumpTo(FirstRow);
        valueBefore = FirstRow;
    }

    /// <summary>Lets the cards move on by one step.</summary>
    public void Step()
    {
        valueBefore = scroll.Value;

        if (IsCalm)
        {
            Finish();
        }
        else
        {
            scroll.StepTo(FirstRow);
        }
    }

    /// <summary>Says whether one sees the whole card when the grid lies still.</summary>
    /// <param name="index">The number of the card.</param>
    public bool IsInView(int index)
    {
        int row = index / Columns;
        return index >= 0 && index < Count && row >= FirstRow && row < FirstRow + RowsInView;
    }

    /// <summary>Gives the place of a card, also of one that cannot be seen.</summary>
    /// <param name="index">The number of the card.</param>
    /// <param name="blend">How far the picture is between the last two steps, from 0 to 1.</param>
    /// <returns>The middle of the card with its size. It lies flat with its front up.</returns>
    public Pose GetPose(int index, float blend = 1f)
    {
        return CreatePose(index, float.Lerp(valueBefore, scroll.Value, blend));
    }

    /// <summary>
    /// Gives the place that a card has as soon as the grid lies still. Keys and a gamepad need this one: while the grid scrolls, a card passes things that
    /// are beside or above the grid, and a press to the side would go to one of those.
    /// </summary>
    /// <param name="index">The number of the card.</param>
    public Pose GetRestingPose(int index)
    {
        return CreatePose(index, FirstRow);
    }

    /// <summary>Finds the card at a place, such as below the mouse. The space between two cards belongs to the nearer one.</summary>
    /// <param name="place">The place on the table.</param>
    /// <returns>The number of the card, or null when there is none or when the place is outside of the area.</returns>
    public int? Find(Vector3 place)
    {
        Vector3 way = place - middle;

        if (MathF.Abs(way.X) > Math.Min(size.X, Columns * ColumnWidth) / 2f || MathF.Abs(way.Z) > size.Y / 2f)
        {
            return null;
        }

        int column = Math.Clamp((int)MathF.Floor((way.X / ColumnWidth) + (Columns / 2f)), 0, Columns - 1);
        int row = (int)MathF.Floor(((way.Z + (size.Y / 2f)) / RowHeight) + scroll.Value);
        int index = (row * Columns) + column;
        return index >= 0 && index < Count ? index : null;
    }

    private Pose CreatePose(int index, float firstRow)
    {
        ThrowIfNotThere(index);
        float column = (index % Columns) - ((Columns - 1) / 2f);
        float row = (index / Columns) - firstRow;
        Vector3 place = new(column * ColumnWidth, 0f, (row * RowHeight) + ((RowHeight - size.Y) / 2f));
        return new Pose(middle + place, Quaternion.Identity, Scale);
    }

    private void GoTo(int row)
    {
        FirstRow = Math.Clamp(row, 0, LastFirstRow);
    }

    private void ThrowIfNotThere(int index)
    {
        if (index < 0 || index >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The grid has {Count} cards, and the first one is 0.");
        }
    }
}
