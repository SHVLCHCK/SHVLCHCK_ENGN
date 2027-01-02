// 270102_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws the page for keys and buttons with the texts and boxes of a <see cref="MenuPainter"/>.</summary>
internal sealed class ControlsMenuPainter(MenuPainter painter, Font font)
{
    public void Draw(Frame frame, ControlsMenu menu)
    {
        MenuStyle style = menu.Style;
        ControlsScreen screen = menu.Screen;
        float bottom = screen.MessageTop + style.Note.LineHeight;
        painter.DrawPanel(frame, style, menu.GetRow(0) with { Top = screen.HeadingTop, Height = bottom - screen.HeadingTop });
        painter.WriteHeading(frame, screen.Heading, style.Heading, style.DesignWidth / 2f, screen.HeadingTop);
        DrawTitles(frame, menu);

        for (int line = menu.Lines.FirstVisible; line < menu.Lines.FirstVisible + menu.Lines.ShownCount; line++)
        {
            DrawLine(frame, menu, line);
        }

        painter.DrawScrollBar(frame, style, menu.Lines, menu.GetRow(menu.Lines.FirstVisible));

        if (menu.DescribeMessage(font.CanDraw) is string message)
        {
            Color color = menu.IsMessageWarning ? screen.WarningColor : style.SelectedColor;
            MenuBox place = menu.GetRow(0) with { Top = screen.MessageTop, Height = style.Note.LineHeight };
            Write(frame, menu, message, style.Note with { Color = color }, place, TextAlignment.Center);
        }
    }

    private void DrawTitles(Frame frame, ControlsMenu menu)
    {
        MenuBox row = menu.GetRow(menu.Lines.FirstVisible);
        MenuBox above = row with { Top = row.Top - row.Height };
        ControlsTexts texts = menu.Screen.Texts;
        TextStyle look = menu.Style.Note;
        Write(frame, menu, texts.Keyboard, look, menu.GetCell(above, ControlDevice.Keyboard));
        Write(frame, menu, texts.Mouse, look, menu.GetCell(above, ControlDevice.Mouse));
        Write(frame, menu, texts.Gamepad, look, menu.GetCell(above, ControlDevice.Gamepad));
    }

    private void DrawLine(Frame frame, ControlsMenu menu, int line)
    {
        MenuStyle style = menu.Style;
        MenuBox row = menu.GetRow(line);
        bool isSelected = line == menu.SelectedIndex;
        TextStyle look = isSelected ? style.Item with { Color = style.SelectedColor } : style.Item;

        if (isSelected)
        {
            painter.DrawSelectedRow(frame, menu.IsResetSelected ? menu.GetReset(line) : row, style.SelectedRowColor);
        }

        if (menu.FindAction(line) is not ChangeableAction action)
        {
            Write(frame, menu, menu.GetText(line), look, row);
            return;
        }

        Write(frame, menu, action.Text, look, row with { Width = menu.Screen.NameWidth });
        IReadOnlyList<InputControl> controls = menu.Controls.GetControls(action.Action);
        InputControl? usedTwice = menu.FindDoubleUse(line)?.Control;

        foreach (ControlDevice device in Enum.GetValues<ControlDevice>())
        {
            DrawCell(frame, menu, look, menu.GetCell(row, device), [.. controls.Where(control => ChosenControls.FindDevice(control) == device)], usedTwice);
        }

        if (menu.IsChanged(line))
        {
            Write(frame, menu, menu.Screen.Texts.Reset, look, menu.GetReset(line));
        }
    }

    private void DrawCell(
        Frame frame, ControlsMenu menu, TextStyle look, MenuBox cell, InputControl[] controls, InputControl? usedTwice)
    {
        string names = string.Join(", ", controls.Select(control => menu.Controls.Describe(control, font.CanDraw)));
        bool isWarning = usedTwice is InputControl control && controls.Contains(control);
        Write(frame, menu, names, isWarning ? look with { Color = menu.Screen.WarningColor } : look, cell);
    }

    /// <summary>Writes a text into the middle of a box from top to bottom, and smaller when it is too long.</summary>
    private void Write(
        Frame frame, ControlsMenu menu, string content, TextStyle look, MenuBox box, TextAlignment alignment = TextAlignment.Left)
    {
        if (content.Length == 0)
        {
            return;
        }

        MenuStyle style = menu.Style;
        float space = Math.Max(1f, box.Width - style.RowMargin);
        float width = font.MeasureWidth(content, look.LineHeight);
        float lineHeight = width > space ? look.LineHeight * space / width : look.LineHeight;
        float x = alignment == TextAlignment.Center ? box.Center.X : box.Left + (style.RowMargin / 2f);
        painter.Write(frame, content, look with { LineHeight = lineHeight }, x, box.Center.Y - (lineHeight / 2f), alignment);
    }
}
