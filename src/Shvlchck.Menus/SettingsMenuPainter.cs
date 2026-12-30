// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws the page for settings with the texts and boxes of a <see cref="MenuPainter"/>.</summary>
internal sealed class SettingsMenuPainter(MenuPainter painter, Font font)
{

    /// <summary>How much smaller a message gets with each try to fit it, and where that ends, because nobody could read it.</summary>
    private const float SmallerShare = 0.95f;
    private const float SmallestShare = 0.4f;

    public void Draw(Frame frame, SettingsMenu menu)
    {
        MenuStyle style = menu.Style;
        SettingsScreen screen = menu.Screen;
        painter.Write(frame, screen.Heading, style.Heading, style.DesignWidth / 2f, screen.HeadingTop);

        for (int index = menu.Lines.FirstVisible; index < menu.Lines.FirstVisible + menu.Lines.ShownCount; index++)
        {
            DrawRow(frame, menu, index);
        }

        painter.DrawScrollBar(frame, style, menu.Lines, menu.GetRow(menu.Lines.FirstVisible));

        if (menu.Question is string question)
        {
            WriteMessage(frame, menu, question, style.Item, screen.ListTop, menu.GetRow(0).Top - screen.ListTop);
        }
        else if (menu.FindMessage() is (string message, bool isWarning))
        {
            Color color = isWarning ? screen.WarningColor : style.Note.Color;
            WriteMessage(frame, menu, message, style.Note with { Color = color }, screen.MessageTop, screen.MessageHeight);
        }
    }

    private void DrawRow(Frame frame, SettingsMenu menu, int index)
    {
        MenuStyle style = menu.Style;
        MenuBox row = menu.GetRow(index);

        if (menu.Rows[index].IsHeading)
        {
            Write(frame, menu, menu.GetText(index), style.Note with { Color = style.Slider.FullColor }, row, TextAlignment.Left);
            return;
        }

        bool isSelected = index == menu.Lines.Selected;

        if (isSelected)
        {
            painter.DrawBox(frame, row, style.SelectedRowColor);
        }

        Color color = isSelected ? style.SelectedColor : style.Item.Color;
        TextStyle look = style.Item with { Color = menu.IsAvailable(index) ? color : menu.Screen.UnavailableColor };

        if (menu.GetValue(index) is not string value)
        {
            Write(frame, menu, menu.GetText(index), look, row, TextAlignment.Left);
            return;
        }

        // The keys to the left and right do something in such a line, which only a sign can tell.
        string shownValue = isSelected && menu.HasChoices(index) ? $"< {value} >" : value;
        MenuBox left = row with { Width = FindTextWidth(menu, index, row, font.MeasureWidth(shownValue, look.LineHeight)) };
        Write(frame, menu, menu.GetText(index), look, left, TextAlignment.Left);
        Write(frame, menu, shownValue, look, row with { Left = left.Right, Width = row.Width - left.Width }, TextAlignment.Right);

        if (menu.GetNumber(index) is int number)
        {
            painter.DrawSlider(frame, style.Slider, menu.GetSlider(index), number / 100f);
        }
    }

    /// <summary>The text of a line ends before its bar. Without one, it ends before the value, but never before the middle.</summary>
    private static float FindTextWidth(SettingsMenu menu, int index, MenuBox row, float valueWidth)
    {
        return menu.GetNumber(index) is null
            ? MathF.Max(row.Width / 2f, row.Width - valueWidth - (2f * menu.Style.RowMargin))
            : menu.GetSlider(index).Left - row.Left;
    }


    /// <summary>Writes a text into the middle of a box from top to bottom, and smaller when it is too long.</summary>
    private void Write(Frame frame, SettingsMenu menu, string content, TextStyle look, MenuBox box, TextAlignment alignment)
    {
        float margin = menu.Style.RowMargin;
        float space = MathF.Max(1f, box.Width - (1.5f * margin));
        float width = font.MeasureWidth(content, look.LineHeight);
        float lineHeight = width > space ? look.LineHeight * space / width : look.LineHeight;
        float x = alignment == TextAlignment.Right ? box.Right - margin : box.Left + margin;
        painter.Write(frame, content, look with { LineHeight = lineHeight }, x, box.Center.Y - (lineHeight / 2f), alignment);
    }

    /// <summary>Writes a text that can have several lines, because it explains something. It gets smaller until it fits into its height.</summary>
    private void WriteMessage(Frame frame, SettingsMenu menu, string content, TextStyle look, float top, float height)
    {
        float width = menu.Screen.RowWidth;
        float lineHeight = look.LineHeight;
        IReadOnlyList<string> lines = SplitIntoLines(content, lineHeight, width);

        while (lines.Count * lineHeight > height && lineHeight > look.LineHeight * SmallestShare)
        {
            lineHeight *= SmallerShare;
            lines = SplitIntoLines(content, lineHeight, width);
        }

        for (int index = 0; index < lines.Count; index++)
        {
            painter.Write(
                frame, lines[index], look with { LineHeight = lineHeight }, menu.Style.DesignWidth / 2f, top + (index * lineHeight));
        }
    }

    private IReadOnlyList<string> SplitIntoLines(string content, float lineHeight, float width)
    {
        return new Text(font, content) { LineHeight = lineHeight, WrapWidth = width }.SplitIntoLines();
    }
}
