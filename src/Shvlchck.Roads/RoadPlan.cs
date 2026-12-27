// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>A closed road and the land beside it, for data files. One unit is one meter.</summary>
/// <remarks>X goes to the right, Z to the near side, and the road goes from the first point to the next ones and back.</remarks>
public sealed record RoadPlan
{
    /// <summary>Gets the name of the surface that the road is made of, where no stretch says something else.</summary>
    [DataValue("What the road is made of, where no stretch says something else. It is the name of a surface.")]
    public required string Surface { get; init; }

    /// <summary>Gets the name of the surface that the two edges beside the road are made of.</summary>
    [DataValue("What the two edges beside the road are made of. It is the name of a surface.")]
    public required string EdgeSurface { get; init; }

    /// <summary>Gets the name of the surface that the ground beside the road is made of.</summary>
    [DataValue("What the ground beside the road is made of. It is the name of a surface.")]
    public required string GroundSurface { get; init; }

    /// <summary>Gets the line down the middle of the road, in the direction of driving. The last point leads back to the first one.</summary>
    [DataValue(
        "The line down the middle of the road, in the direction of driving. The last point leads back to the first one. The road "
            + "goes straight from corner to corner, and each corner is rounded.")]
    public required IReadOnlyList<RoadPoint> Points { get; init; }

    /// <summary>Gets the parts of the road with a wall or with another surface, or null for none.</summary>
    [DataValue("Parts of the road with a wall or with another surface. Where two of them overlap, the later one counts for the surface.")]
    public IReadOnlyList<RoadStretch>? Stretches { get; init; }

    /// <summary>Gets the hills and hollows beside the road, or null for none.</summary>
    [DataValue("Hills and hollows beside the road. The ground is as high as the road close to it, and rises to a hill from there.")]
    public IReadOnlyList<GroundHill>? Hills { get; init; }

    /// <summary>Gets the buildings, or null for none.</summary>
    [DataValue("The buildings. They must not stand on the road or its edges.")]
    public IReadOnlyList<RoadBuilding>? Buildings { get; init; }

    /// <summary>A file was checked by its schema already, but a plan can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        foreach (RoadPoint point in Points)
        {
            point.ThrowIfWrong();
        }

        foreach (GroundHill hill in Hills ?? [])
        {
            hill.ThrowIfWrong();
        }

        foreach (RoadBuilding building in Buildings ?? [])
        {
            building.ThrowIfWrong();
        }
    }
}
