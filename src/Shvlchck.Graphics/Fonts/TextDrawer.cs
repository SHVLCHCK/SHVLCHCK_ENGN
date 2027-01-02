// 270102_code
// 261228_documentation
using System.Numerics;
using System.Text;

namespace Shvlchck.Graphics.Fonts;

/// <summary>Turns a text into one sprite for each character.</summary>
internal static class TextDrawer
{
    /// <summary>Makes the sprites and gives each one to the frame.</summary>
    /// <param name="frame">The frame to draw on.</param>
    /// <param name="text">The text.</param>
    /// <param name="isOnScreen">True for the screen, where Y points down. False for the world, where it points up.</param>
    public static void Draw(Frame frame, in Text text, bool isOnScreen)
    {
        text.ThrowIfImpossible();
        float down = isOnScreen ? 1f : -1f;
        float top = text.Position.Y;
        ThrowIfTurnedOnScreen(text, isOnScreen);

        foreach (TextLine line in text.GetLines())
        {
            if (isOnScreen && text.Clip is ScreenArea clip && (top >= clip.Bottom || top + (2f * text.LineHeight) <= clip.Top))
            {
                top += text.LineHeight;
                continue;
            }

            DrawLine(frame, text, line, top, down, isOnScreen);
            top += down * text.LineHeight;
        }
    }

    private static void DrawLine(Frame frame, in Text text, TextLine line, float top, float down, bool isOnScreen)
    {
        float scale = text.Scale;
        float x = text.Position.X + GetShift(text.Alignment, line.Width * scale);

        foreach (Rune rune in text.Content.AsSpan(line.Start, line.Length).EnumerateRunes())
        {
            FontCharacter character = text.Font.GetCharacter(rune);

            if (character.HasPicture)
            {
                Vector2 size = new(character.Width, character.Height);
                Vector2 center = new Vector2(character.Left, character.Top) + (size / 2f);
                Sprite sprite = new(text.Font.Sheet)
                {
                    Region = character.Region,
                    Position = Turn(text, new Vector3(
                        x + (center.X * scale), top + (down * center.Y * scale), text.Position.Z)),
                    Turn = text.Turn,
                    Outline = text.Outline,
                    OutlineWidth = text.Outline is null ? 0f : text.OutlineWidth * text.Font.LineHeight / character.Height,
                    Size = size * scale,
                    Tint = text.Color,
                    Glow = text.Glow,
                    Layer = text.Layer,
                };
                DrawSprite(frame, sprite, isOnScreen ? text.Clip : null, isOnScreen);
            }

            x += character.Advance * scale;
        }
    }

    /// <summary>Moves a place around the place of the text, as far as the text is turned.</summary>
    private static Vector3 Turn(in Text text, Vector3 place)
    {
        return text.Turn is Quaternion turn ? text.Position + Vector3.Transform(place - text.Position, turn) : place;
    }

    private static void ThrowIfTurnedOnScreen(in Text text, bool isOnScreen)
    {
        if (isOnScreen && text.Turn is not null)
        {
            throw new ArgumentException("A text on the screen cannot be turned. Draw it in the world with Frame.Draw, or leave out its Turn.", nameof(text));
        }
    }

    private static void DrawSprite(Frame frame, in Sprite sprite, ScreenArea? clip, bool isOnScreen)
    {
        if (clip is ScreenArea visible)
        {
            frame.DrawOnScreen(sprite, visible);
        }
        else if (isOnScreen)
        {
            frame.DrawOnScreen(sprite);
        }
        else
        {
            frame.Draw(sprite);
        }
    }

    private static float GetShift(TextAlignment alignment, float lineWidth)
    {
        return alignment switch
        {
            TextAlignment.Center => -lineWidth / 2f,
            TextAlignment.Right => -lineWidth,
            _ => 0f,
        };
    }
}
