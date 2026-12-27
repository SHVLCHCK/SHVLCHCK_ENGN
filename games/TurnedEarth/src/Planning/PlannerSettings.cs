// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Planning;

/// <summary>How much a planner compares. More makes it stronger and slower.</summary>
/// <param name="PlansKept">How many unfinished turns are kept after each move.</param>
/// <param name="PlansAnswered">For how many finished turns the other side's answer is imagined. 0 looks at no answer.</param>
/// <param name="AnswersKept">How many unfinished answers are kept after each move of the other side.</param>
/// <param name="MostSituations">How many situations are looked at in all. It never looks at more.</param>
/// <param name="AlmostEqual">How far below the best score a plan can be so that chance may still choose it.</param>
internal sealed record PlannerSettings(int PlansKept, int PlansAnswered, int AnswersKept, int MostSituations, int AlmostEqual);
