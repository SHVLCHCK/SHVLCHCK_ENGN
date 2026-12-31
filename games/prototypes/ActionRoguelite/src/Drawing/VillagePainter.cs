// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Writes over the village: its name, the bricks at home, and what she can do where she stands.</summary>
/// <param name="village">The texts of the village.</param>
/// <param name="look">The colors and the size of texts, which are those of a night.</param>
/// <param name="font">The font.</param>
/// <param name="shapes">Draws boxes.</param>
internal sealed class VillagePainter(VillageTexts village, NightLookFile look, Font font, PlainShapes shapes)
{
    /// <summary>In heights of a line: the space at the edge of the picture and around a text.</summary>
    private const float Margin = 0.6f;

    /// <summary>How wide a line can be, as a part of the width of the picture.</summary>
    private const float MostWidth = 0.8f;

    private (int Number, string Text) bricksShown = (-1, "");
    private (string Light, string Text) title = ("", "");
    private (string Prompt, bool IsGamepadInUse) shownFor = ("", false);
    private string shown = "";

    /// <param name="frame">The frame.</param>
    /// <param name="visit">What happens in the village.</param>
    /// <param name="light">The name of the light.</param>
    /// <param name="textScale">How large the player wants texts.</param>
    /// <param name="nameKeys">Puts the names of keys and buttons into a text.</param>
    /// <param name="isGamepadInUse">Whether the player uses a gamepad, which has other names for its buttons.</param>
    public void Draw(Frame frame, VillageVisit visit, string light, float textScale, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        ScreenSize screen = frame.ScreenSize;
        float lineHeight = look.Texts.LineHeight * screen.Height * textScale;

        if (title.Light != light)
        {
            title = (light, village.Title.Replace("{light}", light, StringComparison.Ordinal));
        }

        Write(frame, title.Text, lineHeight, new Vector2(screen.Width / 2f, lineHeight * (Margin + 0.5f)));

        int bricks = visit.Stay.KeptBricks;

        if (bricksShown.Number != bricks)
        {
            bricksShown = (bricks, village.Bricks.Replace("{bricks}", bricks.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        }

        frame.DrawOnScreen(new Text(font, bricksShown.Text)
        {
            LineHeight = lineHeight,
            Position = new Vector3(screen.Width - (lineHeight * Margin), lineHeight * Margin, 0f),
            Alignment = TextAlignment.Right,
            Color = look.Texts.PlaceColor,
        });

        string prompt = visit.FindPrompt();

        if (prompt.Length == 0)
        {
            return;
        }

        if (shownFor != (prompt, isGamepadInUse))
        {
            shownFor = (prompt, isGamepadInUse);
            shown = nameKeys(prompt);
        }

        Write(frame, shown, lineHeight, new Vector2(screen.Width / 2f, screen.Height - (lineHeight * 3f)));
    }

    private void Write(Frame frame, string content, float lineHeight, Vector2 middle)
    {
        Text text = new(font, content)
        {
            LineHeight = lineHeight,
            Alignment = TextAlignment.Center,
            Color = look.Texts.Color,
            WrapWidth = frame.ScreenSize.Width * MostWidth,
        };
        Vector2 size = text.Measure();
        shapes.DrawBox(frame, middle, size + new Vector2(lineHeight * Margin * 2f), look.Texts.Behind);
        frame.DrawOnScreen(text with { Position = new Vector3(middle.X, middle.Y - (size.Y / 2f), 0f) });
    }
}
