using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>Draws a conversation in a box at the lower edge of the screen.</summary>
/// <param name="style">The sizes and colors.</param>
/// <param name="font">The font.</param>
/// <param name="plainSquare">One white pixel, one unit large, which becomes the boxes.</param>
internal sealed class TalkBoxPainter(TalkBoxStyle style, Font font, SpriteSheet plainSquare)
{
    /// <summary>The triangle is made of this many rows, each narrower than the one above, so that it looks like pixel art.</summary>
    private const int RowsOfSign = 4;

    /// <param name="frame">The picture to draw on.</param>
    /// <param name="box">The conversation.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public void Draw(Frame frame, TalkBox box, int stepsPerSecond)
    {
        DesignFit fit = DesignFit.Create(style, frame.ScreenSize);
        MenuBox panel = FindPanel();
        Fill(frame, fit, panel, style.Panel);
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
        else if (box.IsWaitingForButton && IsSignVisible(box.StepsOfWaiting, stepsPerSecond))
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

    private void DrawChoices(Frame frame, in DesignFit fit, TalkBox box, in MenuBox textPanel)
    {
        ChoicesStyle choices = style.Choices;
        float height = (2f * style.Margin) + (box.Choices.Count * choices.RowHeight);
        MenuBox panel = new(textPanel.Right - choices.Width, textPanel.Top - choices.SpaceBelow - height, choices.Width, height);
        Fill(frame, fit, panel, style.Panel);

        for (int index = 0; index < box.Choices.Count; index++)
        {
            MenuBox row = new(panel.Left, panel.Top + style.Margin + (index * choices.RowHeight), panel.Width, choices.RowHeight);
            bool isSelected = index == box.SelectedChoice;

            if (isSelected)
            {
                Fill(frame, fit, row, choices.SelectedRowColor);
            }

            float top = row.Center.Y - (choices.Text.LineHeight / 2f);
            Color color = isSelected ? choices.SelectedColor : choices.Text.Color;
            Write(frame, fit, box.Choices[index].Text, choices.Text, color, row.Left + style.Margin, top);
        }
    }

    private bool IsSignVisible(int stepsOfWaiting, int stepsPerSecond)
    {
        int stepsOfBlink = Math.Max(1, (int)MathF.Round(style.GoOnSign.SecondsOfBlink * stepsPerSecond));
        return stepsOfWaiting / stepsOfBlink % 2 == 0;
    }

    private void DrawSign(Frame frame, in DesignFit fit, in MenuBox panel)
    {
        float rowHeight = style.GoOnSign.Width / 2f / RowsOfSign;
        float middle = panel.Right - style.Margin - (style.GoOnSign.Width / 2f);
        float top = panel.Bottom - style.Margin - (rowHeight * RowsOfSign);

        for (int row = 0; row < RowsOfSign; row++)
        {
            float width = style.GoOnSign.Width * (RowsOfSign - row) / RowsOfSign;
            Fill(frame, fit, new MenuBox(middle - (width / 2f), top + (row * rowHeight), width, rowHeight), style.GoOnSign.Color);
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

    private void Fill(Frame frame, in DesignFit fit, in MenuBox box, Color color)
    {
        frame.DrawOnScreen(new Sprite(plainSquare)
        {
            Position = new Vector3(fit.ToScreen(box.Center), 0f),
            Size = new Vector2(box.Width, box.Height) * fit.Scale,
            Tint = color,
        });
    }

    /// <summary>Where the picture that the style describes is on a real screen: as large as possible, and in the middle.</summary>
    /// <param name="Scale">How many pixels one unit of the style has.</param>
    /// <param name="Origin">The top left corner of the picture, in pixels.</param>
    private readonly record struct DesignFit(float Scale, Vector2 Origin)
    {
        public static DesignFit Create(TalkBoxStyle style, ScreenSize screen)
        {
            Vector2 design = new(style.DesignWidth, style.DesignHeight);
            Vector2 pixels = new(screen.Width, screen.Height);
            float scale = MathF.Min(pixels.X / design.X, pixels.Y / design.Y);
            return new DesignFit(scale, (pixels - (design * scale)) / 2f);
        }

        public Vector2 ToScreen(Vector2 place)
        {
            return Origin + (place * Scale);
        }
    }
}
