// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A computer player for the <see cref="RowGame"/>, who thinks a little in each step so that the picture never stops.</summary>
internal sealed class RowOpponent(RowGame game, TurnPlannerSettings settings, int situationsPerStep, RandomNumbers random)
{
    private readonly TurnPlanner<RowSituation, RowEnd> planner = new(game);

    public void BeginTurn(RowSituation situation)
    {
        planner.Begin(situation, settings, random);
    }

    /// <summary>Thinks for one step of the game.</summary>
    /// <returns>The moves of the turn, or null while it still thinks.</returns>
    public IReadOnlyList<RowEnd>? Step()
    {
        planner.Step(situationsPerStep);
        return planner.IsDone ? planner.ChosenPlan.Moves : null;
    }
}
