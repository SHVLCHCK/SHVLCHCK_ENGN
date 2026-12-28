// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Conversations;

/// <summary>How the box looks in which somebody talks, and how fast the words appear, for data files.</summary>
public sealed record ConversationStyle
{
    /// <summary>Gets the file of the font.</summary>
    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    /// <summary>Gets the width of the picture that all places and sizes here are for.</summary>
    [DataValue(
        "The width of the picture that all places and sizes here are for. On other screens the box grows or shrinks.",
        Minimum = 100,
        Maximum = 10000)]
    public required float DesignWidth { get; init; }

    /// <summary>Gets the height of that picture.</summary>
    [DataValue("The height of that picture.", Minimum = 100, Maximum = 10000)]
    public required float DesignHeight { get; init; }

    /// <summary>Gets the width of the box.</summary>
    [DataValue("The width of the box. It is in the middle of the picture.", Minimum = 50, Maximum = 10000)]
    public required float Width { get; init; }

    /// <summary>Gets the space below the box.</summary>
    [DataValue("The space below the box.", Minimum = 0, Maximum = 10000)]
    public required float SpaceBelow { get; init; }

    /// <summary>Gets the space between the edges of the box and its words.</summary>
    [DataValue("The space between the edges of the box and its words.", Minimum = 0, Maximum = 1000)]
    public required float Margin { get; init; }

    /// <summary>Gets how many lines of text are visible at once.</summary>
    [DataValue("How many lines of text are visible at once. A longer text scrolls.", Minimum = 1, Maximum = 20)]
    public required int VisibleLines { get; init; }

    /// <summary>Gets the color of the box, and of the one with the choices.</summary>
    [DataValue("The color of the box, and of the one with the choices.")]
    public required Color Panel { get; init; }

    /// <summary>Gets how the name of who speaks looks.</summary>
    [DataValue("The name of who speaks, above the text.")]
    public required TextStyle Name { get; init; }

    /// <summary>Gets how the words look.</summary>
    [DataValue("The words.")]
    public required TextStyle Text { get; init; }

    /// <summary>Gets how the choices look.</summary>
    [DataValue("The choices, in a box of their own above the right end of the text.")]
    public required ChoicesStyle Choices { get; init; }

    /// <summary>Gets how the small triangle looks that says that the button leads on.</summary>
    [DataValue("The small triangle that shows when the button leads on.")]
    public required GoOnSignStyle GoOnSign { get; init; }

    /// <summary>Gets how fast the words appear.</summary>
    [DataValue("How fast the words appear.")]
    public required TypingSpeed Typing { get; init; }

    /// <summary>
    /// Splits a text into the lines that it has in the box. With more of them than <see cref="VisibleLines"/> it scrolls, which a game may not
    /// want.
    /// </summary>
    /// <param name="font">The font of the box. For measuring only, it can be loaded without a graphics device.</param>
    /// <param name="words">The text.</param>
    public IReadOnlyList<string> SplitIntoLines(Font font, string words)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(words);
        return new Text(font, words) { LineHeight = Text.LineHeight, WrapWidth = GetTextWidth() }.SplitIntoLines();
    }

    /// <summary>Gives how wide a line of text can be, so that the triangle at the end of the last line has room too.</summary>
    internal float GetTextWidth()
    {
        return MathF.Max(1f, Width - (2f * Margin) - GoOnSign.Width);
    }

    /// <summary>Gives how wide the text of a choice can be.</summary>
    internal float GetChoiceWidth()
    {
        return MathF.Max(1f, Choices.Width - (2f * Margin));
    }
}
