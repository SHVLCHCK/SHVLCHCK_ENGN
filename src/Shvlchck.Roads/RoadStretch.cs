// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>A part of a road that differs from the rest, for data files.</summary>
public sealed record RoadStretch
{
    /// <summary>Gets the name of the point where it begins, in the direction of driving.</summary>
    [DataValue("The name of the point where it begins, in the direction of driving.")]
    public required string From { get; init; }

    /// <summary>Gets the name of the point where it ends.</summary>
    [DataValue("The name of the point where it ends.")]
    public required string To { get; init; }

    /// <summary>
    /// Gets the name of the surface that the road is made of here. Null leaves it as it is: what an earlier stretch that overlaps this one
    /// says, or else what the whole road is made of.
    /// </summary>
    [DataValue("What the road is made of here. It is the name of a surface. Left out, an earlier stretch that overlaps this one still counts, and otherwise it is the same as for the whole road.")]
    public string? Surface { get; init; }

    /// <summary>
    /// Gets whether this stretch puts a wall along the left edge. False and null add none, and do not take away one that another stretch
    /// puts there.
    /// </summary>
    [DataValue("Whether a wall stands along the left edge. Left out, there is none.")]
    public bool? LeftWall { get; init; }

    /// <summary>
    /// Gets whether this stretch puts a wall along the right edge. False and null add none, and do not take away one that another stretch
    /// puts there.
    /// </summary>
    [DataValue("Whether a wall stands along the right edge. Left out, there is none.")]
    public bool? RightWall { get; init; }
}
