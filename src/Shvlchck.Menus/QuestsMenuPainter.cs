// 270102_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws the page of a <see cref="QuestsMenu"/>.</summary>
internal sealed class QuestsMenuPainter(MenuPainter painter)
{
    public void Draw(Frame frame, QuestsMenu menu)
    {
        MenuStyle style = menu.Style;
        QuestsScreen screen = menu.Screen;
        painter.DrawPanel(frame, style, menu.GetRow(0) with { Top = screen.HeadingTop, Height = menu.Button.Bottom - screen.HeadingTop });
        painter.WriteHeading(frame, screen.Heading, style.Heading, style.DesignWidth / 2f, screen.HeadingTop);

        for (int index = menu.Lines.FirstVisible; index < menu.Lines.FirstVisible + menu.Lines.ShownCount; index++)
        {
            DrawRow(frame, menu, index);
        }

        if (menu.Rows.Count == 0)
        {
            painter.WriteInto(frame, screen.Texts.Empty, style.Note, menu.GetRow(0), style.RowMargin, TextAlignment.Center);
        }

        painter.DrawScrollBar(frame, style, menu.Lines, menu.GetRow(menu.Lines.FirstVisible));
        painter.DrawSelectedRow(frame, menu.Button, style.SelectedRowColor);
        painter.WriteInto(
            frame, screen.Texts.Back, style.Item with { Color = style.SelectedColor }, menu.Button, style.RowMargin, TextAlignment.Center);
    }

    private void DrawRow(Frame frame, QuestsMenu menu, int index)
    {
        QuestRow row = menu.Rows[index];
        MenuStyle style = menu.Style;
        MenuBox box = menu.GetRow(index);
        (TextStyle look, float margin) = row.Kind switch
        {
            QuestRowKind.Heading => (style.Item with { Color = style.Slider.FullColor }, 0f),
            QuestRowKind.Name => (style.Item, style.RowMargin),
            _ => (style.Note, 2f * style.RowMargin),
        };

        if (row.IsDone && row.Kind != QuestRowKind.Heading)
        {
            look = look with { Color = menu.Screen.DoneColor };
        }

        painter.WriteInto(frame, row.Text, look, box, margin, TextAlignment.Left);
    }
}
