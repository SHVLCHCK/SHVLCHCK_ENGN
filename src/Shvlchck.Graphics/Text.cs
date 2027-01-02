// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Fonts;

namespace Shvlchck.Graphics;

/// <summary>
/// Words to draw, on the screen with <see cref="Frame.DrawOnScreen(in Text)"/> or in the world with
/// <see cref="Frame.Draw(in Text)"/>.
/// </summary>
/// <remarks>
/// All sizes are in pixels on the screen, and in units in the world. A line break in the content, written <c>\n</c>, starts
/// a new line.
/// </remarks>
/// <param name="Font">The font that has the pictures of the characters.</param>
/// <param name="Content">The words. The font must have all of their characters, which <see cref="Font.CanDraw"/> finds out.</param>
public readonly record struct Text(Font Font, string Content)
{
    /// <summary>The widest line around letters, as a part of the height of a line.</summary>
    public const float WidestOutline = 0.12f;

    /// <summary>Gets where the text is. Y is the top of the first line, and <see cref="Alignment"/> says what X is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets the distance from the top of one line to the top of the next, which must be above 0.</summary>
    /// <remarks>It includes the space between the lines, so the letters are smaller.</remarks>
    public required float LineHeight { get; init; }

    /// <summary>Gets the color. The font's pictures are multiplied by it, and a lower alpha fades the text.</summary>
    public Color Color { get; init; } = Color.White;

    /// <summary>
    /// Gets how the text is turned around its <see cref="Position"/>, such as on a card that lies on a table, or null when it faces the positive Z
    /// direction. It is only for the world.
    /// </summary>
    public Quaternion? Turn { get; init; }

    /// <summary>Gets the line around the letters, or null for none. It needs a font from <see cref="Font.LoadSharp"/>.</summary>
    /// <remarks>It makes a text easy to read on a picture.</remarks>
    public Color? Outline { get; init; }

    /// <summary>Gets how wide the line around the letters is, as a part of <see cref="LineHeight"/>, from 0 to <see cref="WidestOutline"/>.</summary>
    public float OutlineWidth { get; init; } = 0.06f;

    /// <summary>Gets how the text shines by itself in a dark world. It counts only for pictures with <see cref="WorldEffects"/>.</summary>
    public Glow Glow { get; init; }

    /// <summary>Gets which part of each line is at the position.</summary>
    public TextAlignment Alignment { get; init; }

    /// <summary>Gets how wide a line can be, or null to start new lines only at line breaks.</summary>
    /// <remarks>
    /// A line that is too long goes on in the next one after a space. A word that does not fit in a line of its own is split.
    /// </remarks>
    public float? WrapWidth { get; init; }

    /// <summary>Gets the part of the screen in which the text can be seen, or null for all of it. Letters are cut off at its sides.</summary>
    /// <remarks>It counts only for <see cref="Frame.DrawOnScreen(in Text)"/>.</remarks>
    public ScreenArea? Clip { get; init; }

    /// <summary>Gets the draw layer. A higher layer always covers a lower one, whatever their positions are.</summary>
    public int Layer { get; init; }

    /// <summary>Finds out how large the text is when it is drawn, with all its lines.</summary>
    /// <returns>The width of the longest line, and the height of all lines together.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the font or content is missing, or a size is not an ordinary number above 0.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the font does not have one of the characters.
    /// </exception>
    public Vector2 Measure()
    {
        ThrowIfImpossible();
        float width = 0f;
        int lineCount = 0;

        foreach (TextLine line in GetLines())
        {
            width = Math.Max(width, line.Width);
            lineCount++;
        }

        return new Vector2(width, lineCount * Font.LineHeight) * Scale;
    }

    /// <summary>Gives the lines as they are drawn, such as for a text that appears bit by bit without a word that jumps to the next line.</summary>
    /// <returns>The lines from top to bottom, without the line breaks and the spaces where a line was wrapped. There is always at least one.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the font or content is missing, or a size is not an ordinary number above 0.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the font does not have one of the characters.
    /// </exception>
    public IReadOnlyList<string> SplitIntoLines()
    {
        ThrowIfImpossible();
        List<string> lines = [];

        foreach (TextLine line in GetLines())
        {
            lines.Add(Content.Substring(line.Start, line.Length));
        }

        return lines;
    }

    /// <summary>How much larger the text is than in the font's picture.</summary>
    internal float Scale => LineHeight / Font.LineHeight;

    internal TextLines GetLines()
    {
        return new TextLines(Font, Content, WrapWidth / Scale ?? float.PositiveInfinity);
    }

    internal void ThrowIfImpossible()
    {
        if (Font is null || Content is null)
        {
            throw new ArgumentException("The text has no font or no content. Create it with new Text(font, content).");
        }

        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotAboveZero(LineHeight, nameof(LineHeight));
        NumberCheck.ThrowIfOutside(OutlineWidth, 0f, WidestOutline, nameof(OutlineWidth));

        if (WrapWidth is float width)
        {
            NumberCheck.ThrowIfNotAboveZero(width, nameof(WrapWidth));
        }
    }
}
