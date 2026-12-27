// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Balance.Playing;

namespace Shvlchck.Games.TurnedEarth.Balance.Measuring;

/// <summary>One line of the report: something that should be true, and how to find out whether it is.</summary>
/// <param name="Group">The battle that it is about.</param>
/// <param name="Text">What is measured, for the reader.</param>
/// <param name="GoalText">The target, for the reader.</param>
/// <param name="Goal">When the result is good.</param>
/// <param name="Needed">The contests that it compares. It is empty when it is about whatever was played.</param>
/// <param name="Measure">Finds the result.</param>
internal sealed record Question(string Group, string Text, string GoalText, Goal Goal, IReadOnlyList<Contest> Needed, Func<Results, MeasuredShare> Measure);
