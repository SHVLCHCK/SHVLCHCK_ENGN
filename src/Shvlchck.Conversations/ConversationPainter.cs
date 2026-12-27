// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Conversations;

/// <summary>Draws a conversation in a box at the lower edge of the screen, and the choices in another one above it.</summary>
/// <remarks>It stays ready until the game ends. Dispose it only when the game makes another one, such as after reading its data again.</remarks>
public sealed class ConversationPainter : IDisposable
{
    /// <summary>The triangle is made of this many rows, each narrower than the one above, so that it looks like pixel art.</summary>
    private const int RowsOfSign = 4;

    private readonly ConversationStyle style;
    private readonly Font font;
    private readonly PlainBoxes boxes;

    /// <summary>Prepares for drawing. Call this while the game loads.</summary>
    /// <param name="style">The sizes and colors.</param>
    /// <param name="font">The font, which <see cref="Font.Load"/> reads with the name in <see cref="ConversationStyle.Font"/>.</param>
    /// <param name="graphics">The graphics card.</param>
    public ConversationPainter(ConversationStyle style, Font font, GraphicsDevice graphics)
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

    /// <summary>Draws a conversation on top of everything that was drawn before.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="box">The conversation.</param>
    public void Draw(Frame frame, ConversationBox box)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(box);
        DesignFit fit = DesignFit.Create(style.DesignWidth, style.DesignHeight, frame.ScreenSize);
        MenuBox panel = FindPanel();
        boxes.Draw(frame, fit, panel, style.Panel);
        float textLeft = panel.Left + style.Margin;
        float top = panel.Top + style.Margin;

        if (box.Who is string who)
        {
            Write(frame, fit, who, style.Name, style.Name.Color, textLeft, top);
        }

        for (int place = 0; place < style.VisibleLines; place++)
        {
            float lineTop = top + style.Name.LineHeight + (place * style.Text.LineHeight);
            Write(frame, fit, box.Text.GetVisibleLine(place), style.Text, style.Text.Color, textLeft, lineTop);
        }

        if (box.Choices.Count > 0)
        {
            DrawChoices(frame, fit, box, panel);
        }
        else if (box.IsGoOnSignVisible)
        {
            DrawSign(frame, fit, panel);
        }
    }

    /// <summary>Finds the box with the text, which always has the same size.</summary>
    private MenuBox FindPanel()
    {
        float height = (2f * style.Margin) + style.Name.LineHeight + (style.VisibleLines * style.Text.LineHeight);
        return new MenuBox((style.DesignWidth - style.Width) / 2f, style.DesignHeight - style.SpaceBelow - height, style.Width, height);
    }

    private void DrawChoices(Frame frame, in DesignFit fit, ConversationBox box, in MenuBox textPanel)
    {
        ChoicesStyle choices = style.Choices;
        float height = (2f * style.Margin) + (box.Choices.Count * choices.RowHeight);
        MenuBox panel = new(textPanel.Right - choices.Width, textPanel.Top - choices.SpaceBelow - height, choices.Width, height);
        boxes.Draw(frame, fit, panel, style.Panel);

        for (int index = 0; index < box.Choices.Count; index++)
        {
            MenuBox row = new(panel.Left, panel.Top + style.Margin + (index * choices.RowHeight), panel.Width, choices.RowHeight);
            bool isSelected = index == box.SelectedChoice;

            if (isSelected)
            {
                boxes.Draw(frame, fit, row, choices.SelectedRowColor);
            }

            float top = row.Center.Y - (choices.Text.LineHeight / 2f);
            Color color = isSelected ? choices.SelectedColor : choices.Text.Color;
            Write(frame, fit, box.Choices[index].Text, choices.Text, color, row.Left + style.Margin, top);
        }
    }

    private void DrawSign(Frame frame, in DesignFit fit, in MenuBox panel)
    {
        float rowHeight = style.GoOnSign.Width / 2f / RowsOfSign;
        float middle = panel.Right - style.Margin - (style.GoOnSign.Width / 2f);
        float top = panel.Bottom - style.Margin - (rowHeight * RowsOfSign);

        for (int row = 0; row < RowsOfSign; row++)
        {
            float width = style.GoOnSign.Width * (RowsOfSign - row) / RowsOfSign;
            boxes.Draw(frame, fit, new MenuBox(middle - (width / 2f), top + (row * rowHeight), width, rowHeight), style.GoOnSign.Color);
        }
    }

    private void Write(Frame frame, in DesignFit fit, string content, TextStyle textStyle, Color color, float left, float top)
    {
        frame.DrawOnScreen(new Text(font, content)
        {
            Position = new Vector3(fit.ToScreen(new Vector2(left, top)), 0f),
            LineHeight = textStyle.LineHeight * fit.Scale,
            Color = color,
        });
    }
}
