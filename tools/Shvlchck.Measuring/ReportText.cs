// 261227_code
// 261227_documentation
using System.Globalization;
using System.Text;

namespace Shvlchck.Measuring;

/// <summary>Writes parts of a report, as text that is readable in a console and also as Markdown.</summary>
public static class ReportText
{
    /// <summary>Adds a table with the answers to questions.</summary>
    /// <typeparam name="TContest">What the program calls a contest.</typeparam>
    /// <typeparam name="TResult">What is remembered about one game.</typeparam>
    /// <param name="text">The report.</param>
    /// <param name="groupTitle">What the groups of the questions are, such as <c>Level</c>.</param>
    /// <param name="questions">The questions.</param>
    /// <param name="games">What was played.</param>
    public static void AddQuestions<TContest, TResult>(
        StringBuilder text, string groupTitle, IEnumerable<Question<TContest, TResult>> questions, MeasuredGames<TContest, TResult> games)
        where TContest : notnull
    {
        ArgumentNullException.ThrowIfNull(questions);
        List<string[]> rows = [[groupTitle, "Question", "Target", "Result", "Sure to be between", "Met"]];

        foreach (Question<TContest, TResult> question in questions)
        {
            MeasuredShare share = question.Measure(games);
            rows.Add(
            [
                question.Group,
                question.Text,
                question.GoalText,
                Format(share.Value),
                $"{Format(share.Lowest)} and {Format(share.Highest)}",
                Describe(question.Goal.Judge(share)),
            ]);
        }

        AddTable(text, rows);
    }

    /// <summary>Adds a table whose columns are as wide as their longest text.</summary>
    /// <param name="text">The report.</param>
    /// <param name="rows">The rows, all equally long. The first one is the heading.</param>
    /// <exception cref="ArgumentException">Thrown when there is no row, or when one is longer or shorter than the first.</exception>
    public static void AddTable(StringBuilder text, IReadOnlyList<string[]> rows)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0 || rows.Any(row => row.Length != rows[0].Length))
        {
            throw new ArgumentException("A table needs a heading, and as many texts in every row as in the heading.", nameof(rows));
        }

        int[] widths = [.. Enumerable.Range(0, rows[0].Length).Select(column => rows.Max(row => row[column].Length))];

        foreach ((int index, string[] row) in rows.Index())
        {
            text.AppendLine($"| {string.Join(" | ", row.Select((cell, column) => cell.PadRight(widths[column])))} |");

            if (index == 0)
            {
                text.AppendLine($"|{string.Join("|", widths.Select(width => new string('-', width + 2)))}|");
            }
        }
    }

    /// <summary>Writes a number with one digit after the point, in the same way on every computer.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text, such as <c>46.9</c>.</returns>
    public static string Format(double value)
    {
        return value.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static string Describe(Verdict verdict)
    {
        return verdict switch
        {
            Verdict.Met => "yes",
            Verdict.MetButClose => "yes, close",
            Verdict.MissedButClose => "NO, close",
            Verdict.Missed => "NO",
            _ => "no game counted",
        };
    }
}
