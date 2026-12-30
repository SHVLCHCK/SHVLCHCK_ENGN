// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Conversations;

/// <summary>How fast the words appear, for data files.</summary>
public sealed record TypingSpeed
{
    private const float SlowShare = 0.6f;
    private const float FastShare = 2f;
    private const float MostLettersPerSecond = 10000f;

    /// <summary>Gets how many letters appear in one second.</summary>
    [DataValue("How many letters appear in one second.", Minimum = 1, Maximum = MostLettersPerSecond)]
    public required float LettersPerSecond { get; init; }

    /// <summary>Gets how long it waits after the end of a sentence, in seconds.</summary>
    [DataValue("How long it waits after the end of a sentence, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsAfterSentence { get; init; }

    /// <summary>Gets how long a long text takes to scroll by one line, in seconds.</summary>
    [DataValue("How long a long text takes to scroll by one line, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsPerScrolledLine { get; init; }

    /// <summary>Gets how long the choices show before one can be chosen, in seconds.</summary>
    [DataValue(
        "How long the choices show before one can be chosen, in seconds. So nobody chooses by accident who only wants to read on.",
        Minimum = 0,
        Maximum = 5)]
    public required float SecondsBeforeChoosing { get; init; }

    /// <summary>Gives the same speed as the player wants to read it.</summary>
    /// <param name="speed">The player's choice, such as <see cref="PlayerSettings.TextSpeed"/>. Without one, nothing changes.</param>
    /// <returns>The speed. The wait before one can choose stays, because it is there against accidents.</returns>
    public TypingSpeed At(ReadingSpeed? speed)
    {
        return speed switch
        {
            ReadingSpeed.Slow => this with { LettersPerSecond = LettersPerSecond * SlowShare },
            ReadingSpeed.Fast => this with { LettersPerSecond = LettersPerSecond * FastShare },
            ReadingSpeed.AtOnce => this with { LettersPerSecond = MostLettersPerSecond, SecondsAfterSentence = 0f },
            _ => this,
        };
    }
}
