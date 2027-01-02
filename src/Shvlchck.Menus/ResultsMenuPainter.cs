// 270102_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws the page with results with the texts and boxes of a <see cref="MenuPainter"/>.</summary>
internal sealed class ResultsMenuPainter(MenuPainter painter)
{
    public void Draw(Frame frame, ResultsMenu menu)
    {
        MenuStyle style = menu.Style;
        ResultsScreen screen = menu.Screen;
        painter.DrawPanel(frame, style, menu.GetRow(0) with { Top = screen.HeadingTop, Height = menu.Button.Bottom - screen.HeadingTop });
        painter.WriteHeading(frame, screen.Heading, style.Heading, style.DesignWidth / 2f, screen.HeadingTop);
        DrawName(frame, menu);

        for (int index = menu.Lines.FirstVisible; index < menu.Lines.FirstVisible + menu.Lines.ShownCount; index++)
        {
            DrawLine(frame, menu, index);
        }

        if (menu.List.Lines.Count == 0)
        {
            Write(frame, menu, screen.Texts.Empty, style.Note, menu.GetRow(0), TextAlignment.Center);
        }

        painter.DrawScrollBar(frame, style, menu.Lines, menu.GetRow(menu.Lines.FirstVisible));

        if (menu.Message is string message)
        {
            MenuBox row = menu.GetNameRow() with { Top = screen.MessageTop };
            Write(frame, menu, message, style.Item with { Color = screen.NewColor }, row, TextAlignment.Center);
        }

        painter.DrawSelectedRow(frame, menu.Button, style.SelectedRowColor);
        Write(frame, menu, menu.ButtonText, style.Item with { Color = style.SelectedColor }, menu.Button, TextAlignment.Center);
    }

    private void DrawName(Frame frame, ResultsMenu menu)
    {
        TextStyle look = menu.Style.Item with { Color = menu.Style.Slider.FullColor };
        MenuBox row = menu.GetNameRow();

        if (menu.HasSeveralLists)
        {
            MenuBox before = menu.GetArrow(isNext: false);
            MenuBox next = menu.GetArrow(isNext: true);
            painter.DrawBox(frame, before, menu.Style.SelectedRowColor);
            painter.DrawBox(frame, next, menu.Style.SelectedRowColor);
            painter.Write(frame, "<", look, before.Center.X, before.Center.Y - (look.LineHeight / 2f));
            painter.Write(frame, ">", look, next.Center.X, next.Center.Y - (look.LineHeight / 2f));
            row = row with { Left = before.Right, Width = next.Left - before.Right };
        }

        Write(frame, menu, menu.List.Name, look, row, TextAlignment.Center);
    }

    private void DrawLine(Frame frame, ResultsMenu menu, int index)
    {
        ResultLine line = menu.List.Lines[index];
        MenuBox row = menu.GetRow(index);
        TextStyle look = menu.IsNew(index) ? menu.Style.Item with { Color = menu.Screen.NewColor } : menu.Style.Item;
        float placeWidth = menu.Screen.PlaceWidth;
        float half = (row.Width - placeWidth) / 2f;

        Write(frame, menu, ResultsMenu.WritePlace(menu.Screen.Texts.Place, index), look, row with { Width = placeWidth }, TextAlignment.Left);
        Write(frame, menu, line.Value, look, row with { Left = row.Right - half, Width = half }, TextAlignment.Right);

        if (line.Text is string text)
        {
            Write(frame, menu, text, look, row with { Left = row.Left + placeWidth, Width = half }, TextAlignment.Left);
        }
    }

    private void Write(Frame frame, ResultsMenu menu, string content, TextStyle look, MenuBox box, TextAlignment alignment)
    {
        painter.WriteInto(frame, content, look, box, menu.Style.RowMargin, alignment);
    }
}
