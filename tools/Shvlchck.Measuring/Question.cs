// 261227_code
// 261227_documentation
namespace Shvlchck.Measuring;

/// <summary>One line of a report: something that should be true, and how to find out whether it is.</summary>
/// <typeparam name="TContest">What the program calls a contest.</typeparam>
/// <typeparam name="TResult">What is remembered about one game.</typeparam>
/// <param name="Group">What it is about, such as the name of a level.</param>
/// <param name="Text">What is measured, for the reader.</param>
/// <param name="GoalText">The target, for the reader, such as <c>45 to 55</c>.</param>
/// <param name="Goal">When the result is good.</param>
/// <param name="Needed">The contests that it compares. It is empty when it is about whatever was played.</param>
/// <param name="Measure">Finds the result, usually with one of the methods of <see cref="MeasuredShare"/>.</param>
public sealed record Question<TContest, TResult>(
    string Group,
    string Text,
    string GoalText,
    Goal Goal,
    IReadOnlyList<TContest> Needed,
    Func<MeasuredGames<TContest, TResult>, MeasuredShare> Measure)
    where TContest : notnull;
