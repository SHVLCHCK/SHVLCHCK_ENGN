// 261227_code
// 261227_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Measuring;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Two computer players who play the <see cref="RowGame"/> many times. Together with a number it says what happens.</summary>
internal sealed record RowContest(string Name, TurnPlannerSettings Tested, TurnPlannerSettings Opponent);

/// <summary>Finds out whether thinking about the answer of the other side is worth it.</summary>
internal static class RowMeasuring
{
    private static readonly TurnPlannerSettings Greedy = new()
    {
        PlansKept = 10,
        PlansAnswered = 0,
        AnswersKept = 1,
        MostSituations = 1000,
        AlmostEqual = 0,
    };

    private static readonly TurnPlannerSettings Careful = Greedy with { PlansAnswered = 10, AnswersKept = 10 };

    public static string WriteReport(int gamesOfEach, int cores)
    {
        RowContest equal = new("equal", Careful, Careful);
        RowContest careful = new("careful", Careful, Greedy);
        Question<RowContest, int>[] questions =
        [
            new("equal", "Two equal players win equally often", "45 to 55", new Goal(45, 55), [equal], games => MeasureWins(games[equal])),
            new(
                "careful",
                "Whoever thinks about the answer wins",
                "more than 50",
                new Goal(50, null) { IsMoreThanLeast = true },
                [careful],
                games => MeasureWins(games[careful])),
        ];

        Measurement<RowContest, int> measurement = new([equal, careful], gamesOfEach, Play, cores);
        MeasuredGames<RowContest, int> played = measurement.Finish();

        StringBuilder report = new();
        ReportText.AddQuestions(report, "Contest", questions, played);
        return report.ToString();
    }

    // Everything follows from the number, so a game can be played again. The two take turns in who begins.
    private static int Play(RowContest contest, int number)
    {
        RandomNumbers random = new(number);
        RowGame game = new([.. Enumerable.Range(0, 12).Select(_ => random.NextInteger(0, 9))], coinsInTurn: 2);
        RowSituation situation = game.Begin();
        int testedSide = number % 2;
        TurnPlanner<RowSituation, RowEnd> planner = new(game);

        while (situation.First <= situation.Last)
        {
            planner.Begin(situation, game.GetSide(situation) == testedSide ? contest.Tested : contest.Opponent, random);
            planner.Step(int.MaxValue);

            foreach (RowEnd move in planner.ChosenPlan.Moves)
            {
                game.TryMove(situation, move);
            }
        }

        return game.Judge(situation, testedSide);
    }

    private static MeasuredShare MeasureWins(IReadOnlyList<int> leads)
    {
        int[] decided = [.. leads.Where(lead => lead != 0)];
        return MeasuredShare.OfYesAndNo(decided.Count(lead => lead > 0), decided.Length);
    }
}
