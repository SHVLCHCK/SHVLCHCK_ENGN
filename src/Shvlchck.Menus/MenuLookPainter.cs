// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws the raised parts of a <see cref="MenuLook"/>.</summary>
/// <param name="look">The look.</param>
/// <param name="letters">The letters of the headings, or null when there are none.</param>
/// <param name="signs">The sign beside the chosen line, or null when there is none.</param>
internal sealed class MenuLookPainter(MenuLook look, RaisedLetters? letters, SignSheet? signs)
{
    private const float UsualHeightShare = 0.7f;
    private const float UsualPanelMargin = 24f;

    /// <summary>A panel never touches the edge of the picture that the places are for.</summary>
    private const float SmallestEdge = 6f;

    public MenuLook Look => look;

    /// <summary>Whether a text can be written with raised letters.</summary>
    public bool CanWrite(string text)
    {
        return letters is not null && letters.CanWrite(text);
    }

    /// <summary>Writes a heading. A heading that is too long gets smaller.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="fit">Where the picture is that all places are for.</param>
    /// <param name="text">The text.</param>
    /// <param name="words">How it looks.</param>
    /// <param name="lineHeight">The height of its line.</param>
    /// <param name="place">The top of the line, and its middle or one of its ends.</param>
    /// <param name="alignment">Which one.</param>
    /// <param name="space">How wide it can be.</param>
    public void Write(Frame frame, in DesignFit fit, string text, RaisedWords words, float lineHeight, Vector2 place, TextAlignment alignment, float space)
    {
        float height = lineHeight * (look.Heading?.HeightShare ?? UsualHeightShare);
        float width = letters!.MeasureWidth(text, words, height);
        float shown = width > space ? height * space / width : height;
        Vector2 top = place + new Vector2(0f, (lineHeight - shown) / 2f);
        letters.DrawOnScreen(frame, text, words, fit.ToScreen(top), shown * fit.Scale, alignment);
    }

    /// <summary>Draws the panel behind what is on it.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="fit">Where the picture is that all places are for.</param>
    /// <param name="style">The sizes of the menus.</param>
    /// <param name="content">What is on the panel.</param>
    /// <param name="parts">What it is made of.</param>
    public void DrawPanel(Frame frame, in DesignFit fit, MenuStyle style, in MenuBox content, IReadOnlyList<RaisedPart> parts)
    {
        float margin = look.PanelMargin ?? UsualPanelMargin;
        float left = MathF.Max(content.Left - margin, SmallestEdge);
        float top = MathF.Max(content.Top - margin, SmallestEdge);
        float right = MathF.Min(content.Right + margin, style.DesignWidth - SmallestEdge);
        float bottom = MathF.Min(content.Bottom + margin, style.DesignHeight - SmallestEdge);
        DrawParts(frame, fit, new MenuBox(left, top, right - left, bottom - top), parts);
    }

    /// <summary>Draws the sign at the left end of the chosen line.</summary>
    public void DrawMark(Frame frame, in DesignFit fit, in MenuBox row, float rowMargin)
    {
        if (look.Mark is MenuMark mark)
        {
            MenuBox box = new(row.Left + ((rowMargin - mark.Size) / 2f), row.Center.Y - (mark.Size / 2f), mark.Size, mark.Size);
            DrawParts(frame, fit, box, mark.Parts, mark.Sign);
        }
    }

    public void DrawParts(Frame frame, in DesignFit fit, in MenuBox box, IReadOnlyList<RaisedPart> parts, string? sign = null)
    {
        for (int index = 0; index < parts.Count; index++)
        {
            RaisedPart part = parts[index];
            frame.DrawOnScreen(part.CreateRelief(new Vector2(box.Width, box.Height), fit.Scale) with
            {
                Position = new Vector3(fit.ToScreen(box.Center + new Vector2(0f, part.Down ?? 0f)), 0f),
                Signs = sign is null ? null : signs,
                Sign = sign,
            });
        }
    }
}
