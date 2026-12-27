// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>How the box looks in which somebody talks, and how fast the words appear, for data files.</summary>
internal sealed record TalkBoxStyle
{
    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue(
        "The width of the picture that all places and sizes here are for. On other screens the box grows or shrinks.",
        Minimum = 100,
        Maximum = 10000)]
    public required float DesignWidth { get; init; }

    [DataValue("The height of that picture.", Minimum = 100, Maximum = 10000)]
    public required float DesignHeight { get; init; }

    [DataValue("The width of the box. It is in the middle of the picture.", Minimum = 50, Maximum = 10000)]
    public required float Width { get; init; }

    [DataValue("The space below the box.", Minimum = 0, Maximum = 10000)]
    public required float SpaceBelow { get; init; }

    [DataValue("The space between the edges of the box and its words.", Minimum = 0, Maximum = 1000)]
    public required float Margin { get; init; }

    [DataValue("How many lines of text are visible at once. A longer text scrolls.", Minimum = 1, Maximum = 20)]
    public required int VisibleLines { get; init; }

    [DataValue("The color of the box, and of the one with the choices.")]
    public required Color Panel { get; init; }

    [DataValue("The name of who speaks, above the text.")]
    public required TextStyle Name { get; init; }

    [DataValue("The words.")]
    public required TextStyle Text { get; init; }

    [DataValue("The choices, in a box of their own above the right end of the text.")]
    public required ChoicesStyle Choices { get; init; }

    [DataValue("The small triangle that shows when the button leads on.")]
    public required GoOnSignStyle GoOnSign { get; init; }

    [DataValue("How fast the words appear.")]
    public required TypingSpeed Typing { get; init; }

    /// <summary>Gives how wide a line of text can be, so that the triangle at the end of the last line has room too.</summary>
    public float GetTextWidth()
    {
        return MathF.Max(1f, Width - (2f * Margin) - GoOnSign.Width);
    }

    /// <summary>Gives how wide the text of a choice can be.</summary>
    public float GetChoiceWidth()
    {
        return MathF.Max(1f, Choices.Width - (2f * Margin));
    }
}

/// <summary>How the choices look, for data files.</summary>
internal sealed record ChoicesStyle
{
    [DataValue("The width of the box with the choices.", Minimum = 50, Maximum = 10000)]
    public required float Width { get; init; }

    [DataValue("The space between this box and the one with the text.", Minimum = 0, Maximum = 1000)]
    public required float SpaceBelow { get; init; }

    [DataValue("The distance from one choice to the next.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    [DataValue("The words of a choice.")]
    public required TextStyle Text { get; init; }

    [DataValue("The color of the words of the selected choice.")]
    public required Color SelectedColor { get; init; }

    [DataValue("The color behind the selected choice.")]
    public required Color SelectedRowColor { get; init; }
}

/// <summary>How the triangle looks that says that the button leads on, for data files.</summary>
internal sealed record GoOnSignStyle
{
    [DataValue("Its width. It is half as high.", Minimum = 1, Maximum = 1000)]
    public required float Width { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How long it shows and then does not show, in seconds each.", Minimum = 0.02, Maximum = 10)]
    public required float SecondsOfBlink { get; init; }
}

/// <summary>How fast the words appear, for data files.</summary>
internal sealed record TypingSpeed
{
    [DataValue("How many letters appear in one second.", Minimum = 1, Maximum = 10000)]
    public required float LettersPerSecond { get; init; }

    [DataValue("How long it waits after the end of a sentence, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsAfterSentence { get; init; }

    [DataValue("How long a long text takes to scroll by one line, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsPerScrolledLine { get; init; }

    [DataValue(
        "How long the choices show before one can be chosen, in seconds. So nobody chooses by accident who only wants to read on.",
        Minimum = 0,
        Maximum = 5)]
    public required float SecondsBeforeChoosing { get; init; }
}
