// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The guide's examples for a computer player and for measuring do what the guide says.</summary>
public sealed class RowGameTests
{
    [Fact]
    public void TheOpponentThinksInPartsAndLeavesNoGoodCoin()
    {
        TurnPlannerSettings settings = new()
        {
            PlansKept = 10, PlansAnswered = 10, AnswersKept = 10, MostSituations = 1000, AlmostEqual = 0,
        };
        RowGame game = new([4, 9, 1, 3]);
        RowOpponent opponent = new(game, settings, situationsPerStep: 1, new RandomNumbers(0));
        opponent.BeginTurn(game.Begin());
        int steps = 1;
        IReadOnlyList<RowEnd>? moves = opponent.Step();

        while (moves is null)
        {
            moves = opponent.Step();
            steps++;
        }

        // Whoever takes the 4 leaves the 9 to the other one.
        Assert.Equal([RowEnd.Right], moves);
        Assert.True(steps > 1);
    }

    [Fact]
    public void TheReportSaysThatThinkingAheadIsWorthIt()
    {
        string report = RowMeasuring.WriteReport(gamesOfEach: 2000, cores: 4);

        string[] lines = report.ReplaceLineEndings("\n").Split('\n');
        Assert.Contains(lines, line => line.StartsWith("| equal ", StringComparison.Ordinal) && line.Contains("| yes", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("| careful ", StringComparison.Ordinal) && line.TrimEnd(' ', '|').EndsWith("yes", StringComparison.Ordinal));
        Assert.Equal(report, RowMeasuring.WriteReport(gamesOfEach: 2000, cores: 2));
    }
}
