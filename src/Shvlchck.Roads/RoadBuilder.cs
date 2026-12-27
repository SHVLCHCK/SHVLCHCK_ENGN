// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>Builds a closed road and the land beside it from a line of points.</summary>
/// <remarks>
/// A game keeps the <see cref="RoadPlan"/> of each road and one <see cref="RoadBuildSettings"/> in its data files. The road only has names
/// for what it is made of. The game decides how a surface feels to a car and how it looks.
/// </remarks>
public static class RoadBuilder
{
    /// <summary>Finds the mistakes in a plan, such as a corner that is too tight or a road that crosses itself.</summary>
    /// <remarks>Call it for every road when the game starts. Otherwise a mistake is found only when a player chooses the road.</remarks>
    /// <param name="plan">The plan.</param>
    /// <param name="settings">How the road is going to be built.</param>
    /// <param name="surfaceNames">The names of the surfaces that the game has.</param>
    /// <returns>A sentence or two for each mistake, which say what to change. The list is empty when there is none.</returns>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    public static IReadOnlyList<string> FindMistakes(
        RoadPlan plan, RoadBuildSettings settings, IReadOnlyCollection<string> surfaceNames)
    {
        ArgumentNullException.ThrowIfNull(surfaceNames);
        ThrowIfWrong(plan, settings);
        return RoadChecks.FindMistakes(plan, settings, surfaceNames);
    }

    /// <summary>Builds a road and the land beside it. The same plan always gives exactly the same land.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="settings">How to build it.</param>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the plan has mistakes. The message has all that <see cref="FindMistakes"/> finds, apart from names of surfaces that do
    /// not exist.
    /// </exception>
    public static Land Build(RoadPlan plan, RoadBuildSettings settings)
    {
        ThrowIfWrong(plan, settings);
        IReadOnlyList<string> mistakes = RoadChecks.FindMistakes(plan, settings, surfaceNames: null);

        return mistakes.Count == 0
            ? LandBuilder.Build(plan, settings)
            : throw new ShvlchckException(RoadErrorCodes.WrongRoad, string.Join(Environment.NewLine, mistakes));
    }

    private static void ThrowIfWrong(RoadPlan plan, RoadBuildSettings settings)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(settings);
        plan.ThrowIfWrong();
        settings.ThrowIfWrong();
    }
}
