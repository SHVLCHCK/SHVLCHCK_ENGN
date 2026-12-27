// 261227_code
// 261227_documentation
using System.Text;

namespace Shvlchck.Measuring.Tests;

public sealed class MeasurementTests
{
    [Fact]
    public void EveryGameIsPlayedOnceAndIsInItsPlace()
    {
        int played = 0;
        Measurement<string, string> measurement = new(
            ["first", "second", "third"],
            gamesOfEach: 40,
            (contest, number) =>
            {
                Interlocked.Increment(ref played);
                return $"{contest} {number}";
            },
            cores: 4);

        measurement.Begin();
        Assert.Equal(3 * 12, played);
        MeasuredGames<string, string> games = measurement.Finish();

        Assert.Equal(3 * 40, played);
        Assert.Equal(40, games.Count);
        Assert.Equal(Enumerable.Range(1, 40).Select(number => $"second {number}"), games["second"]);
        Assert.Equal(3 * 40, games.All.Distinct().Count());
    }

    [Fact]
    public void ItSaysAboutHowLongTheRestTakes()
    {
        Measurement<string, int> measurement = new(
            ["slow"],
            gamesOfEach: 112,
            (_, number) =>
            {
                Thread.Sleep(5);
                return number;
            },
            cores: 2);

        // A hundred games of at least 5 milliseconds are left, two at a time. A busy computer only takes longer.
        Assert.True(measurement.Begin() >= TimeSpan.FromMilliseconds(100 * 5 / 2 * 0.9));
    }

    [Fact]
    public void AFewGamesAreDoneAtOnce()
    {
        Measurement<string, int> measurement = new(["few"], gamesOfEach: 3, (_, number) => number, cores: 1);

        Assert.Equal(TimeSpan.Zero, measurement.Begin());
        Assert.Equal([1, 2, 3], measurement.Finish()["few"]);
    }

    [Fact]
    public void ContestsThatMakeNoSenseAreRefused()
    {
        Assert.Throws<ArgumentException>(() => new Measurement<string, int>([], 1, (_, number) => number, cores: 1));
        Assert.Throws<ArgumentException>(() => new Measurement<string, int>(["same", "same"], 1, (_, number) => number, cores: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Measurement<string, int>(["one"], 0, (_, number) => number, cores: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Measurement<string, int>(["one"], 1, (_, number) => number, cores: 0));
    }

    [Fact]
    public void TheReportHasALineForEachQuestion()
    {
        MeasuredGames<string, bool> games = new Measurement<string, bool>(["half"], 1000, (_, number) => number % 2 == 0, cores: 2).Finish();
        Question<string, bool>[] questions =
        [
            CreateQuestion("Half of them", "45 to 55", new Goal(45, 55)),
            CreateQuestion("Most of them", "at least 52", new Goal(52, null)),
            CreateQuestion("None of them", "0", new Goal(null, 0)),
        ];
        StringBuilder report = new();

        ReportText.AddQuestions(report, "Level", questions, games);

        Assert.Equal(
            """
            | Level | Question     | Target      | Result | Sure to be between | Met       |
            |-------|--------------|-------------|--------|--------------------|-----------|
            | small | Half of them | 45 to 55    | 50.0   | 46.9 and 53.1      | yes       |
            | small | Most of them | at least 52 | 50.0   | 46.9 and 53.1      | NO, close |
            | small | None of them | 0           | 50.0   | 46.9 and 53.1      | NO        |

            """.ReplaceLineEndings("\n"),
            report.ToString().ReplaceLineEndings("\n"));
    }

    [Fact]
    public void ARowWithAnotherLengthIsRefused()
    {
        Assert.Throws<ArgumentException>(() => ReportText.AddTable(new StringBuilder(), []));
        Assert.Throws<ArgumentException>(() => ReportText.AddTable(new StringBuilder(), [["one", "two"], ["one"]]));
    }

    private static Question<string, bool> CreateQuestion(string text, string goalText, Goal goal)
    {
        return new Question<string, bool>(
            "small", text, goalText, goal, ["half"], games => MeasuredShare.OfYesAndNo(games["half"].Count(isYes => isYes), games.Count));
    }
}
