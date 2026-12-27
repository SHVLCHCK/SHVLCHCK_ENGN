// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws a scrolling list on the screen, with a bar at its right edge when not all of it is in view.</summary>
/// <remarks>
/// It draws only the lines. What is behind them, such as a panel, belongs to the game, which draws it first.<br/>
/// It stays ready until the game ends. Dispose it only when the game makes another one, such as after reading its data again.
/// </remarks>
public sealed class ScrollingListPainter : IDisposable
{
    private readonly ScrollingListStyle style;
    private readonly Font font;
    private readonly PlainBoxes boxes;

    /// <summary>Prepares for drawing. Call this while the game loads.</summary>
    /// <param name="style">The sizes and colors.</param>
    /// <param name="font">The font.</param>
    /// <param name="graphics">The graphics card.</param>
    public ScrollingListPainter(ScrollingListStyle style, Font font, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(graphics);
        this.style = style;
        this.font = font;
        boxes = new PlainBoxes(graphics);
    }

    /// <summary>Frees what it needs on the graphics card. The font stays.</summary>
    public void Dispose()
    {
        boxes.Dispose();
    }

    /// <summary>
    /// Draws the lines that show. The list is as high as <see cref="ScrollingListStyle.VisibleLines"/> times
    /// <see cref="ScrollingListStyle.RowHeight"/>.
    /// </summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="list">Which lines show, and which one is selected.</param>
    /// <param name="fit">Where the picture that all sizes are for is on the screen.</param>
    /// <param name="place">The top left corner of the list, in the unit of that picture.</param>
    /// <param name="width">The width of the list with its bar, in the same unit.</param>
    /// <param name="getName">Gives the text at the left end of a line. The first line of the list has the number 0.</param>
    /// <param name="getValue">Gives the text at the right end of a line, or null for none. Without it, no line has one.</param>
    public void Draw(
        Frame frame,
        ScrollingList list,
        in DesignFit fit,
        Vector2 place,
        float width,
        Func<int, string> getName,
        Func<int, string?>? getValue = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(getName);
        Vector2 corner = fit.ToScreen(place);
        float listWidth = width * fit.Scale;
        float rowHeight = style.RowHeight * fit.Scale;
        float barWidth = style.BarWidth * fit.Scale;

        // The bar has its room also in a short list, so that a longer one does not move the words.
        float rowWidth = listWidth - (2f * barWidth);

        for (int shown = 0; shown < list.ShownCount; shown++)
        {
            int index = list.FirstVisible + shown;
            Vector2 rowCorner = new(corner.X, corner.Y + (shown * rowHeight));
            DrawRow(frame, rowCorner, rowWidth, fit.Scale, index == list.Selected, getName(index), getValue?.Invoke(index));
        }

        DrawBar(frame, list, corner.X + listWidth - barWidth, corner.Y, barWidth, list.VisibleLines * rowHeight);
    }

    /// <summary>Draws one line. Its place and size are in pixels.</summary>
    private void DrawRow(Frame frame, Vector2 corner, float width, float scale, bool isSelected, string name, string? value)
    {
        float height = style.RowHeight * scale;
        float margin = style.RowMargin * scale;

        if (isSelected)
        {
            Fill(frame, corner.X, corner.Y, width, height, style.SelectedRowColor);
        }

        float textTop = corner.Y + ((height - (style.Text.LineHeight * scale)) / 2f);
        Color color = isSelected ? style.SelectedColor : style.Text.Color;
        Write(frame, name, color, new Vector2(corner.X + margin, textTop), TextAlignment.Left, scale);

        if (value is not null)
        {
            Write(frame, value, color, new Vector2(corner.X + width - margin, textTop), TextAlignment.Right, scale);
        }
    }

    private void DrawBar(Frame frame, ScrollingList list, float left, float top, float width, float height)
    {
        if (!list.HasMoreAbove && !list.HasMoreBelow)
        {
            return;
        }

        Fill(frame, left, top, width, height, style.BarColor);
        float unit = height / list.Count;
        Fill(frame, left, top + (list.FirstVisible * unit), width, list.ShownCount * unit, style.BarThumbColor);
    }

    private void Write(Frame frame, string content, Color color, Vector2 top, TextAlignment alignment, float scale)
    {
        frame.DrawOnScreen(new Text(font, content)
        {
            Position = new Vector3(top, 0f),
            LineHeight = style.Text.LineHeight * scale,
            Color = color,
            Alignment = alignment,
        });
    }

    private void Fill(Frame frame, float left, float top, float width, float height, Color color)
    {
        boxes.DrawPixels(frame, new Vector2(left + (width / 2f), top + (height / 2f)), new Vector2(width, height), color);
    }
}
