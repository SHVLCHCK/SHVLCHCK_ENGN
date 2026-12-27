// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Talking;

namespace Shvlchck.DeepSett.Tests.Talking;

public sealed class ScrollingTextTests
{
    private const int StepsPerSecond = 10;

    /// <summary>One letter in each step, and one step for each line that scrolls.</summary>
    private static readonly TypingSpeed Speed = new()
    {
        LettersPerSecond = StepsPerSecond, SecondsAfterSentence = 0f, SecondsPerScrolledLine = 1f / StepsPerSecond, SecondsBeforeChoosing = 0f,
    };

    [Fact]
    public void TheLettersAppearOneAfterTheOther()
    {
        ScrollingText text = new(["ab", "c"], visibleLines: 2, Speed, StepsPerSecond);
        Assert.Equal(["", ""], Show(text));

        Assert.Equal(["a|", "ab|", "ab|c"], PlaySteps(text, 3));
        Assert.True(text.IsComplete);
        Assert.False(text.IsWaiting);
    }

    [Fact]
    public void AFasterTextShowsSeveralLettersInOneStep()
    {
        ScrollingText text = new(["abcdefgh"], visibleLines: 1, Speed with { LettersPerSecond = 3 * StepsPerSecond }, StepsPerSecond);

        PlaySteps(text, 2);

        Assert.InRange(text.GetVisibleLine(0).Length, 5, 7);
    }

    [Theory]
    [InlineData("a. b", 5)]
    [InlineData("a.", 0)]
    [InlineData("1.5", 0)]
    [InlineData("a, b", 0)]
    public void ItRestsAfterASentence(string line, int expectedSteps)
    {
        ScrollingText text = new([line, "c"], visibleLines: 2, Speed with { SecondsAfterSentence = 0.5f }, StepsPerSecond);
        int steps = 0;

        while (text.GetVisibleLine(0).Length < line.Length)
        {
            text.Step();
            steps++;
        }

        Assert.InRange(steps, line.Length + expectedSteps, line.Length + expectedSteps + 1);
    }

    [Fact]
    public void TheButtonShowsAllThatFits()
    {
        ScrollingText text = new(["abc", "def"], visibleLines: 2, Speed, StepsPerSecond);
        text.Step();

        text.GoOn();

        Assert.Equal(["abc", "def"], Show(text));
        Assert.True(text.IsComplete);
    }

    [Fact]
    public void ALongTextWaitsAndThenScrollsToTheNextLines()
    {
        ScrollingText text = new(["a", "b", "c", "d", "e"], visibleLines: 2, Speed, StepsPerSecond);
        PlaySteps(text, 20);
        Assert.Equal(["a", "b"], Show(text));
        Assert.True(text.IsWaiting);

        text.GoOn();
        Assert.True(text.IsScrolling);
        Assert.Equal(["b|", "|", "c|"], PlaySteps(text, 3));

        PlaySteps(text, 20);
        Assert.Equal(["c", "d"], Show(text));
        Assert.True(text.IsWaiting);

        // The last page stays full, so what was read last is still there.
        text.GoOn();
        text.GoOn();
        Assert.Equal(["d", "e"], Show(text));
        Assert.True(text.IsComplete);
    }

    [Fact]
    public void EmptyLinesTakeNoTime()
    {
        ScrollingText text = new(["", "a", "", "b"], visibleLines: 4, Speed, StepsPerSecond);

        PlaySteps(text, 2);

        Assert.True(text.IsComplete);
        Assert.True(new ScrollingText([], visibleLines: 2, Speed, StepsPerSecond).IsComplete);
    }

    /// <summary>Half of such a character cannot be drawn.</summary>
    [Fact]
    public void ACharacterOfTwoPartsAppearsAtOnce()
    {
        ScrollingText text = new(["\U0001F954b"], visibleLines: 1, Speed, StepsPerSecond);

        Assert.Equal(["\U0001F954|", "\U0001F954b|"], PlaySteps(text, 2));
    }

    private static string[] Show(ScrollingText text)
    {
        return [text.GetVisibleLine(0), text.GetVisibleLine(1)];
    }

    /// <summary>Lists what is visible after each step. A bar is between the two lines.</summary>
    private static List<string> PlaySteps(ScrollingText text, int steps)
    {
        List<string> seen = [];

        for (int step = 0; step < steps; step++)
        {
            text.Step();
            seen.Add(string.Join('|', Show(text)));
        }

        return seen;
    }
}
