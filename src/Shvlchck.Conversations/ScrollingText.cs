// 261227_code
// 261228_documentation
namespace Shvlchck.Conversations;

/// <summary>
/// A text that appears letter by letter in a space of a few lines. When the space is full it waits, and then scrolls up line by line.
/// </summary>
/// <remarks>
/// A <see cref="ConversationBox"/> makes one for each thing that is said. Use it on its own for a text without a conversation, such as the
/// beginning of a story. It draws nothing: write what <see cref="GetVisibleLine"/> returns for each place.
/// </remarks>
public sealed class ScrollingText
{
    private readonly IReadOnlyList<string> lines;
    private readonly int visibleLines;
    private readonly TypingSpeed speed;
    private readonly float stepSeconds;

    /// <summary>The next letter to appear: its line and its place there. All letters before it are visible or scrolled away.</summary>
    private int nextLine;
    private int nextLetter;

    /// <summary>The characters of all letters that have appeared. A few letters, such as emojis, have two.</summary>
    private int charactersShown;

    /// <summary>The line that will be at the top when the text has scrolled.</summary>
    private int wantedFirstLine;

    private float secondsUntilNext;

    /// <summary>Creates a text of which nothing has appeared yet.</summary>
    /// <param name="lines">The whole text, already split into lines that fit, such as with <see cref="Graphics.Text.SplitIntoLines"/>.</param>
    /// <param name="visibleLines">For how many lines there is space.</param>
    /// <param name="speed">How fast it goes.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public ScrollingText(IReadOnlyList<string> lines, int visibleLines, TypingSpeed speed, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(speed);
        ArgumentOutOfRangeException.ThrowIfLessThan(visibleLines, 1);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);

        if (!(speed.LettersPerSecond > 0f))
        {
            throw new ArgumentException($"{nameof(speed.LettersPerSecond)} is {speed.LettersPerSecond}, but it must be above 0.", nameof(speed));
        }

        this.lines = lines;
        this.visibleLines = visibleLines;
        this.speed = speed;
        stepSeconds = 1f / stepsPerSecond;
        secondsUntilNext = 1f / speed.LettersPerSecond;
        SkipEmptyLines();
    }

    /// <summary>Gets the number of the line at the top, where 0 is the first one of the text.</summary>
    public int FirstLine { get; private set; }

    /// <summary>Gets whether the lines are moving up now.</summary>
    public bool IsScrolling => FirstLine < wantedFirstLine;

    /// <summary>
    /// Gets how many letters have appeared so far. A sign that is made of two characters, such as many emoji, counts once.
    /// </summary>
    public int LettersShown { get; private set; }

    /// <summary>Gets whether the whole text has appeared.</summary>
    public bool IsComplete => nextLine == lines.Count;

    /// <summary>Gets whether the space is full and more text follows.</summary>
    public bool IsWaiting => !IsComplete && !IsScrolling && nextLine >= FirstLine + visibleLines;

    /// <summary>Gives what is visible of a line now.</summary>
    /// <param name="place">Its place, where 0 is the line at the top.</param>
    /// <returns>The letters that have appeared, which is an empty text before the first one.</returns>
    public string GetVisibleLine(int place)
    {
        int line = FirstLine + place;
        return line < nextLine ? lines[line]
            : line == nextLine && !IsComplete ? lines[line][..nextLetter]
            : string.Empty;
    }

    /// <summary>Goes on by one step, at the speed of the text.</summary>
    public void Step()
    {
        if (IsComplete || IsWaiting)
        {
            return;
        }

        secondsUntilNext -= stepSeconds;

        while (secondsUntilNext <= 0f && !IsComplete && !IsWaiting)
        {
            if (IsScrolling)
            {
                FirstLine++;
                secondsUntilNext += speed.SecondsPerScrolledLine;
            }
            else
            {
                secondsUntilNext += ShowNextLetter();
            }
        }
    }

    /// <summary>
    /// Goes on by one step, as far as a voice is. When the space is full, the lines move up by themselves, because the voice goes on too.
    /// </summary>
    /// <param name="characters">
    /// How many characters show, counted over all lines as C# counts them, so that many emoji count twice. Letters that have appeared
    /// stay, also when this is less than before.
    /// </param>
    public void StepTo(int characters)
    {
        secondsUntilNext = MathF.Max(0f, secondsUntilNext - stepSeconds);

        while (charactersShown < characters && !IsComplete)
        {
            if (nextLine < FirstLine + visibleLines)
            {
                ShowNextLetter();
            }
            else if (secondsUntilNext <= 0f)
            {
                FirstLine++;
                wantedFirstLine = Math.Max(wantedFirstLine, FirstLine);
                secondsUntilNext = speed.SecondsPerScrolledLine;
            }
            else
            {
                return;
            }
        }
    }

    /// <summary>Does what the button is for: it shows everything that fits at once, or scrolls on when all of that is visible.</summary>
    public void GoOn()
    {
        if (IsWaiting)
        {
            // The last lines stay full, so what was read last is still there.
            wantedFirstLine = Math.Min(FirstLine + visibleLines, lines.Count - visibleLines);
            secondsUntilNext = speed.SecondsPerScrolledLine;
            return;
        }

        FirstLine = wantedFirstLine;

        while (!IsComplete && !IsWaiting)
        {
            ShowNextLetter();
        }

        secondsUntilNext = 0f;
    }

    /// <summary>Shows one more letter.</summary>
    /// <returns>How long to wait until the next one, in seconds.</returns>
    private float ShowNextLetter()
    {
        string line = lines[nextLine];
        char letter = line[nextLetter];

        // Some characters, such as emojis, are made of two that must never be apart.
        int characters = char.IsHighSurrogate(letter) && nextLetter + 1 < line.Length ? 2 : 1;
        nextLetter += characters;
        charactersShown += characters;
        LettersShown++;
        bool isEndOfWord = nextLetter == line.Length || line[nextLetter] == ' ';
        SkipEmptyLines();
        return (1f / speed.LettersPerSecond) + (isEndOfWord && letter is ('.' or '!' or '?') ? speed.SecondsAfterSentence : 0f);
    }

    /// <summary>Goes to the next line that still has a letter to show, or to the end.</summary>
    private void SkipEmptyLines()
    {
        while (nextLine < lines.Count && nextLetter >= lines[nextLine].Length)
        {
            nextLine++;
            nextLetter = 0;
        }
    }
}
