// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.Roadsides;

/// <summary>A thing that has its place beside the road, for the picture and the physics.</summary>
public readonly record struct StandingThing
{
    /// <summary>Gets the name of its kind.</summary>
    public required string Kind { get; init; }

    /// <summary>Gets where it stands on the ground.</summary>
    public required Vector3 Foot { get; init; }

    /// <summary>Gets how it is turned. Without a turn, its front is on the near side, toward positive Z.</summary>
    public required Quaternion Rotation { get; init; }

    /// <summary>Gets how large it is, where 1 is the size that its kind has in the plan.</summary>
    public required float Size { get; init; }

    /// <summary>Gets how wide it is, in meters.</summary>
    public required float Width { get; init; }

    /// <summary>Gets how high it is, in meters.</summary>
    public required float Height { get; init; }

    /// <summary>Gets how deep it is from its front to its back, in meters.</summary>
    public required float Depth { get; init; }

    /// <summary>Gets whether it is a sign of a corner that goes to the left. An arrow on it then has to point there.</summary>
    public bool IsForLeftCorner { get; init; }
}
