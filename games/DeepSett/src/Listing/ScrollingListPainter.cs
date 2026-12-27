// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.DeepSett.Listing;

/// <summary>Where a list is on the screen, in pixels.</summary>
/// <param name="Left">Its left edge.</param>
/// <param name="Top">Its upper edge.</param>
/// <param name="Width">Its width, with the bar.</param>
/// <param name="Scale">How many pixels one unit of the style has.</param>
internal readonly record struct ScrollingListPlace(float Left, float Top, float Width, float Scale);

/// <summary>Draws a scrolling list, with a bar at its right edge when not all of it is in view.</summary>
/// <param name="style">The sizes and colors.</param>
/// <param name="font">The font.</param>
/// <param name="plainSquare">One white pixel, one unit large, which becomes the boxes.</param>
internal sealed class ScrollingListPainter(ScrollingListStyle style, Font font, SpriteSheet plainSquare)
{
    /// <summary>The space between the edge of a line and its words.</summary>
    private const float RowMargin = 12f;

    /// <param name="frame">The picture to draw on.</param>
    /// <param name="list">Which lines show.</param>
    /// <param name="place">Where.</param>
    /// <param name="getName">Gives the text at the left end of a line.</param>
    /// <param name="getValue">Gives the text at the right end of a line, or null for none.</param>
    public void Draw(Frame frame, ScrollingList list, ScrollingListPlace place, Func<int, string> getName, Func<int, string?> getValue)
    {
        float rowHeight = style.RowHeight * place.Scale;
        float barWidth = style.BarWidth * place.Scale;
        float rowWidth = place.Width - (2f * barWidth);
        float margin = RowMargin * place.Scale;

        for (int shown = 0; shown < list.ShownCount; shown++)
        {
            int index = list.FirstVisible + shown;
            float rowTop = place.Top + (shown * rowHeight);
            bool isSelected = index == list.Selected;

            if (isSelected)
            {
                Fill(frame, place.Left, rowTop, rowWidth, rowHeight, style.SelectedRowColor);
            }

            float textTop = rowTop + ((rowHeight - (style.Text.LineHeight * place.Scale)) / 2f);
            Color color = isSelected ? style.SelectedColor : style.Text.Color;
            Write(frame, getName(index), color, new Vector2(place.Left + margin, textTop), TextAlignment.Left, place.Scale);

            if (getValue(index) is string value)
            {
                Write(frame, value, color, new Vector2(place.Left + rowWidth - margin, textTop), TextAlignment.Right, place.Scale);
            }
        }

        DrawBar(frame, list, place.Left + place.Width - barWidth, place.Top, barWidth, list.VisibleLines * rowHeight);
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

    private void Write(Frame frame, string content, Color color, Vector2 topLeft, TextAlignment alignment, float scale)
    {
        frame.DrawOnScreen(new Text(font, content)
        {
            Position = new Vector3(topLeft, 0f),
            LineHeight = style.Text.LineHeight * scale,
            Color = color,
            Alignment = alignment,
        });
    }

    private void Fill(Frame frame, float left, float top, float width, float height, Color color)
    {
        frame.DrawOnScreen(new Sprite(plainSquare)
        {
            Position = new Vector3(left + (width / 2f), top + (height / 2f), 0f),
            Size = new Vector2(width, height),
            Tint = color,
        });
    }
}
