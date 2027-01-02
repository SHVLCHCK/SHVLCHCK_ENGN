// 270101_code
// 270101_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>Finds a place beside a road for everything in a plan.</summary>
/// <remarks>
/// Nothing stands on the road, in a wall, in a building or in something else, and nothing hides the next part of the road from a driver.
/// What has no room is left out. Only a single thing, whose place somebody chose, is a mistake then.
/// </remarks>
public static class RoadsidePlanner
{
    /// <summary>Finds the mistakes in a plan, such as a kind that does not exist.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="road">The plan of the road.</param>
    /// <param name="surfaceNames">The names of the surfaces that the game has.</param>
    /// <returns>A sentence or two for each mistake, which say what to change. The list is empty when there is none.</returns>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    public static IReadOnlyList<string> FindMistakes(RoadsidePlan plan, RoadPlan road, IReadOnlyCollection<string> surfaceNames)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(road);
        ArgumentNullException.ThrowIfNull(surfaceNames);
        plan.ThrowIfWrong();
        return [.. RoadsideChecks.FindMistakes(plan, road, surfaceNames)];
    }

    /// <summary>Places everything. The same plan on the same road always gives exactly the same things.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="road">The plan of the road.</param>
    /// <param name="land">The land that was built from it.</param>
    /// <returns>The things: first the single ones, then the signs in corners, the rows and the groups.</returns>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the plan has mistakes, or a single thing cannot stand where the plan wants it. The message names all of them.
    /// </exception>
    public static IReadOnlyList<StandingThing> Place(RoadsidePlan plan, RoadPlan road, Land land)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(road);
        ArgumentNullException.ThrowIfNull(land);
        plan.ThrowIfWrong();
        ThrowIfAny(RoadsideChecks.FindMistakes(plan, road, surfaceNames: null));

        RoadsidePlacer placer = new(plan, road, land);
        placer.PlaceAll();
        ThrowIfAny(placer.WithoutRoom.Select(thing => string.Create(
            CultureInfo.InvariantCulture,
            $"The '{thing.Kind}' at x {thing.X} and z {thing.Z} has no room there: it is too close to the road, hides it, is outside of the land, or stands in something else. Move it.")));
        return placer.Things;
    }

    /// <summary>Makes the posts that stop a car, for the physics. Give them to it like the walls of the land.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="things">The things that <see cref="Place"/> found.</param>
    /// <returns>The triangles of an upright post for each thing whose kind has a solid part. The list can be empty.</returns>
    public static IReadOnlyList<LandTriangle> CreateSolidParts(RoadsidePlan plan, IReadOnlyList<StandingThing> things)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(things);
        return [.. things.SelectMany(thing => plan.Kinds[thing.Kind].Solid is SolidPart solid ? SolidPosts.Create(thing, solid) : [])];
    }

    private static void ThrowIfAny(IEnumerable<string> mistakes)
    {
        string text = string.Join(Environment.NewLine, mistakes);

        if (text.Length > 0)
        {
            throw new ShvlchckException(RoadsideErrorCodes.WrongRoadside, text);
        }
    }
}
