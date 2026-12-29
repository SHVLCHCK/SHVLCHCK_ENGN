// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Draws words on the screen, so that all of them can be read: with an edge, inside of the picture, and beside each other.</summary>
internal sealed class WordDrawer(EffectState state)
{
    /// <summary>Letters are at least so high, as a part of the height of the picture.</summary>
    private const float LeastHeight = 0.022f;

    /// <summary>How wide the edge is, as a part of the height of the letters.</summary>
    private const float EdgeWidth = 0.075f;

    /// <summary>How much of the picture stays free at each side, as a part of the height of the letters.</summary>
    private const float Margin = 0.2f;

    /// <summary>What a letter looks like in the middle of the word, as a part of the height of a line: letters are not at its edges.</summary>
    private const float HeightOfLetters = 0.8f;

    private static readonly Vector2[] EdgeDirections =
        [.. Enumerable.Range(0, 8).Select(index => index * MathF.Tau / 8f).Select(angle => new Vector2(MathF.Cos(angle), MathF.Sin(angle)))];

    private readonly (Vector2 Middle, Vector2 Size)[] taken = new (Vector2, Vector2)[WordStore.MostWords];

    public void Draw(Frame frame, Font font, float blend, int layer)
    {
        int takenCount = 0;

        // The oldest one keeps its place, and newer ones look for a free one.
        foreach (ref EffectWord word in state.Words.Words)
        {
            Vector3 place = state.ToPicture(Vector3.Lerp(word.PreviousPlace, word.Place, blend));

            if (frame.FindOnScreen(place) is not Vector2 middle)
            {
                continue;
            }

            float fullHeight = MathF.Max(word.Size * frame.FindPixelsPerUnit(place), frame.ScreenSize.Height * LeastHeight);
            Vector2 fullSize = new(font.MeasureWidth(word.Text, fullHeight), fullHeight * HeightOfLetters);
            middle = FindFreePlace(ref word, middle, fullSize, new Vector2(frame.ScreenSize.Width, frame.ScreenSize.Height), taken.AsSpan(0, takenCount));
            taken[takenCount] = (middle, fullSize);
            takenCount++;

            DrawWord(frame, font, word, middle, fullHeight * word.Part.Size.GetFactor(word.Share), layer);
        }
    }

    /// <summary>Looks above and below, step by step. A word keeps the place that it once found as long as that is free.</summary>
    private static Vector2 FindFreePlace(
        ref EffectWord word, Vector2 middle, Vector2 size, Vector2 screen, ReadOnlySpan<(Vector2 Middle, Vector2 Size)> taken)
    {
        for (int attempt = 0; attempt <= WordStore.MostWords * 2; attempt++)
        {
            int lane = attempt == 0 ? word.Lane : attempt - 1;
            Vector2 place = KeepInside(FindPlaceOfLane(middle, size, lane), size, screen);

            if (!CoversAnother(place, size, taken))
            {
                word.Lane = lane;
                return place;
            }
        }

        return KeepInside(middle, size, screen);
    }

    /// <summary>The lanes are above and below by turns: 1 is one above, 2 one below, 3 two above. After a few, there are columns beside.</summary>
    private static Vector2 FindPlaceOfLane(Vector2 middle, Vector2 size, int lane)
    {
        const int RowsPerColumn = 9;
        (int column, int row) = Math.DivRem(lane, RowsPerColumn);
        return middle + (new Vector2(FindStep(column) * 1.1f, -FindStep(row)) * size);

        static int FindStep(int number)
        {
            return number % 2 == 1 ? (number + 1) / 2 : -number / 2;
        }
    }

    private static Vector2 KeepInside(Vector2 middle, Vector2 size, Vector2 screen)
    {
        Vector2 border = (size / 2f) + new Vector2(size.Y * Margin);
        return Vector2.Max(Vector2.Min(middle, screen - border), Vector2.Min(border, screen / 2f));
    }

    private static bool CoversAnother(Vector2 middle, Vector2 size, ReadOnlySpan<(Vector2 Middle, Vector2 Size)> taken)
    {
        foreach ((Vector2 otherMiddle, Vector2 otherSize) in taken)
        {
            Vector2 away = Vector2.Abs(middle - otherMiddle);
            Vector2 least = (size + otherSize) * 0.49f;

            if (away.X < least.X && away.Y < least.Y)
            {
                return true;
            }
        }

        return false;
    }

    private static void DrawWord(Frame frame, Font font, in EffectWord word, Vector2 middle, float height, int layer)
    {
        float opacity = Math.Clamp(word.Opacity * word.Part.Opacity.GetFactor(word.Share), 0f, 1f);

        if (height < 1f || opacity <= 0f)
        {
            return;
        }

        // Eight edges cover each other, so each one must be fainter for all of them to fade like the word.
        float edgeOpacity = opacity >= 1f ? 1f : opacity * opacity;
        Text text = new(font, word.Text) { LineHeight = height, Alignment = TextAlignment.Center, Layer = layer };
        Vector2 top = middle - new Vector2(0f, height / 2f);
        float width = MathF.Max(height * EdgeWidth, 1f);

        foreach (Vector2 direction in EdgeDirections)
        {
            Vector2 place = top + (direction * width);
            frame.DrawOnScreen(text with { Position = new Vector3(place, 0f), Color = WithOpacity(word.Part.EdgeColor, edgeOpacity) });
        }

        frame.DrawOnScreen(text with { Position = new Vector3(top, 0f), Color = WithOpacity(word.Part.Color, opacity) });
    }

    private static Color WithOpacity(Color color, float opacity)
    {
        return color with { Alpha = color.Alpha * opacity };
    }
}
