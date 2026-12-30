// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Texts as a game has them, to see what an effect of the whole picture does to them.</summary>
internal static class SampleTexts
{
    private static readonly Color MenuColor = new(0.09f, 0.1f, 0.2f);
    private static readonly Color TitleColor = new(1f, 0.8f, 0.3f);
    private static readonly Color ShadeColor = new(0f, 0f, 0f, 0.7f);
    private static readonly string[] Choices = ["Play", "Options", "Quit"];

    /// <summary>Writes points and lives over a game.</summary>
    public static void DrawGame(Frame frame, Font font)
    {
        const float Size = 0.05f;
        float unit = frame.ScreenSize.Height * Size;
        Write(frame, font, "Points 12 480", new Vector2(unit * 0.7f, unit * 0.5f), unit, Color.White, TextAlignment.Left);
        Write(frame, font, "Lives 3", new Vector2(frame.ScreenSize.Width - (unit * 0.7f), unit * 0.5f), unit, Color.White, TextAlignment.Right);
    }

    /// <summary>Draws a whole menu, for changes that begin or end there.</summary>
    public static void DrawMenu(Frame frame, Font font)
    {
        frame.Clear(MenuColor);
        float unit = frame.ScreenSize.Height * 0.1f;
        float middle = frame.ScreenSize.Width / 2f;
        Write(frame, font, "Your game", new Vector2(middle, unit * 1.6f), unit * 1.8f, TitleColor, TextAlignment.Center);

        for (int choice = 0; choice < Choices.Length; choice++)
        {
            Color color = choice == 0 ? Color.White : Color.Blend(MenuColor, Color.White, 0.55f);
            Write(frame, font, Choices[choice], new Vector2(middle, unit * (4.6f + (choice * 1.2f))), unit, color, TextAlignment.Center);
        }
    }

    /// <summary>Writes a line with a dark shade, so that it can be read in front of everything.</summary>
    public static void Write(Frame frame, Font font, string content, Vector2 place, float height, Color color, TextAlignment alignment)
    {
        Vector2 shade = new(MathF.Max(1f, height * 0.05f));
        Text text = new(font, content) { Position = new Vector3(place, 0f), LineHeight = height, Color = color, Alignment = alignment };
        frame.DrawOnScreen(text with { Position = new Vector3(place + shade, 0f), Color = ShadeColor });
        frame.DrawOnScreen(text);
    }
}
