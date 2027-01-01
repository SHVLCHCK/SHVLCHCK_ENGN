// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>What stands beside a road, for data files. It has names for kinds of things, and the game decides how each kind looks.</summary>
/// <remarks>It is a part of a file of your game, like <see cref="RoadPlan"/>, and has no file of its own.</remarks>
public sealed record RoadsidePlan
{
    /// <summary>Gets the number from which the random places come.</summary>
    [DataValue("Any number. Another one puts the things of the groups elsewhere.", Minimum = 0, Maximum = 1000000)]
    public required int Seed { get; init; }

    /// <summary>Gets how far things that stop a car stay away from the road.</summary>
    [DataValue("How far things that stop a car stay at least from the edge of the road.", Minimum = 0, Maximum = 100)]
    public required float LeastSolidGap { get; init; }

    /// <summary>Gets the kinds of things, by their names.</summary>
    [DataValue("The kinds of things, by the names that the rest of this plan uses.")]
    public required IReadOnlyDictionary<string, ThingKind> Kinds { get; init; }

    /// <summary>Gets the signs in sharp corners, or null when there are none.</summary>
    [DataValue("Signs in the sharp corners. Left out, there are none.")]
    public CornerSigns? CornerSigns { get; init; }

    /// <summary>Gets the rows along the road.</summary>
    [DataValue("Things that stand in rows along the road.")]
    public IReadOnlyList<ThingRow>? Rows { get; init; }

    /// <summary>Gets the groups at random places.</summary>
    [DataValue("Things at random places, such as the trees of a wood.")]
    public IReadOnlyList<ThingGroup>? Groups { get; init; }

    /// <summary>Gets the things at chosen places.</summary>
    [DataValue("Single things at a place of your choice.")]
    public IReadOnlyList<SingleThing>? Things { get; init; }

    /// <summary>A file was checked by its schema already, but a plan can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Seed, 0f, 1000000f, nameof(Seed));
        NumberCheck.ThrowIfOutside(LeastSolidGap, 0f, 100f, nameof(LeastSolidGap));
        CornerSigns?.ThrowIfWrong();

        foreach (ThingKind kind in Kinds.Values)
        {
            kind.ThrowIfWrong();
        }

        foreach (ThingRow row in Rows ?? [])
        {
            row.ThrowIfWrong();
        }

        foreach (ThingGroup group in Groups ?? [])
        {
            group.ThrowIfWrong();
        }

        foreach (SingleThing thing in Things ?? [])
        {
            thing.ThrowIfWrong();
        }
    }
}
