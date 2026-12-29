// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws the page for keys and buttons with the texts and boxes of a <see cref="MenuPainter"/>.</summary>
internal sealed class ControlsMenuPainter(MenuPainter painter, Font font, MenuStyle style)
{
    /// <summary>How wide the bar is that shows how far the list is scrolled, as a part of the space between texts.</summary>
    private const float BarShare = 0.25f;

    public void Draw(Frame frame, ControlsMenu menu)
    {
        ControlsScreen screen = menu.Screen;
        painter.Write(frame, screen.Heading, style.Heading, style.DesignWidth / 2f, screen.HeadingTop);
        DrawTitles(frame, menu);

        for (int line = menu.Lines.FirstVisible; line < menu.Lines.FirstVisible + menu.Lines.ShownCount; line++)
        {
            DrawLine(frame, menu, line);
        }

        DrawBar(frame, menu);

        if (menu.DescribeMessage(font.CanDraw) is string message)
        {
            Color color = menu.IsMessageWarning ? screen.WarningColor : style.SelectedColor;
            MenuBox place = menu.GetRow(0) with { Top = screen.MessageTop, Height = style.Note.LineHeight };
            Write(frame, message, style.Note with { Color = color }, place, TextAlignment.Center);
        }
    }

    private void DrawTitles(Frame frame, ControlsMenu menu)
    {
        MenuBox row = menu.GetRow(menu.Lines.FirstVisible);
        MenuBox above = row with { Top = row.Top - menu.Screen.RowHeight };
        ControlsTexts texts = menu.Screen.Texts;
        Write(frame, texts.Keyboard, style.Note, menu.GetCell(above, ControlDevice.Keyboard));
        Write(frame, texts.Mouse, style.Note, menu.GetCell(above, ControlDevice.Mouse));
        Write(frame, texts.Gamepad, style.Note, menu.GetCell(above, ControlDevice.Gamepad));
    }

    private void DrawLine(Frame frame, ControlsMenu menu, int line)
    {
        MenuBox row = menu.GetRow(line);
        bool isSelected = line == menu.SelectedIndex;
        TextStyle look = isSelected ? style.Item with { Color = style.SelectedColor } : style.Item;

        if (isSelected)
        {
            painter.DrawBox(frame, menu.IsResetSelected ? menu.GetReset(line) : row, style.SelectedRowColor);
        }

        if (menu.FindAction(line) is not ChangeableAction action)
        {
            Write(frame, menu.GetText(line), look, row);
            return;
        }

        Write(frame, action.Text, look, row with { Width = menu.Screen.NameWidth });
        IReadOnlyList<InputControl> controls = menu.Controls.GetControls(action.Action);
        InputControl? usedTwice = menu.FindDoubleUse(line)?.Control;

        foreach (ControlDevice device in Enum.GetValues<ControlDevice>())
        {
            DrawCell(frame, menu, look, menu.GetCell(row, device), [.. controls.Where(control => ChosenControls.FindDevice(control) == device)], usedTwice);
        }

        if (menu.IsChanged(line))
        {
            Write(frame, menu.Screen.Texts.Reset, look, menu.GetReset(line));
        }
    }

    private void DrawCell(
        Frame frame, ControlsMenu menu, TextStyle look, MenuBox cell, InputControl[] controls, InputControl? usedTwice)
    {
        string names = string.Join(", ", controls.Select(control => menu.Controls.Describe(control, font.CanDraw)));
        bool isWarning = usedTwice is InputControl control && controls.Contains(control);
        Write(frame, names, isWarning ? look with { Color = menu.Screen.WarningColor } : look, cell);
    }

    /// <summary>Shows how far the list is scrolled. A list that shows completely has no bar.</summary>
    private void DrawBar(Frame frame, ControlsMenu menu)
    {
        ScrollingList lines = menu.Lines;

        if (!lines.HasMoreAbove && !lines.HasMoreBelow)
        {
            return;
        }

        MenuBox first = menu.GetRow(lines.FirstVisible);
        float height = lines.ShownCount * first.Height;
        MenuBox bar = new(first.Right + (style.RowMargin * BarShare), first.Top, style.RowMargin * BarShare, height);
        painter.DrawBox(frame, bar, style.Slider.EmptyColor);
        painter.DrawBox(
            frame,
            bar with { Top = bar.Top + (height * lines.FirstVisible / lines.Count), Height = height * lines.ShownCount / lines.Count },
            style.Slider.FullColor);
    }

    /// <summary>Writes a text into the middle of a box from top to bottom, and smaller when it is too long.</summary>
    private void Write(Frame frame, string content, TextStyle look, MenuBox box, TextAlignment alignment = TextAlignment.Left)
    {
        if (content.Length == 0)
        {
            return;
        }

        float space = Math.Max(1f, box.Width - style.RowMargin);
        float width = font.MeasureWidth(content, look.LineHeight);
        float lineHeight = width > space ? look.LineHeight * space / width : look.LineHeight;
        float x = alignment == TextAlignment.Center ? box.Center.X : box.Left + (style.RowMargin / 2f);
        painter.Write(frame, content, look with { LineHeight = lineHeight }, x, box.Center.Y - (lineHeight / 2f), alignment);
    }
}
