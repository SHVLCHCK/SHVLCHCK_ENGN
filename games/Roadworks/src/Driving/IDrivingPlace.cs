// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>Somewhere to drive.</summary>
internal interface IDrivingPlace
{
    /// <summary>Everything that the car can touch.</summary>
    IReadOnlyList<Surface> Surfaces { get; }

    /// <summary>The height of the lowest ground. A car far below it has fallen out.</summary>
    float LowestHeight { get; }

    /// <summary>Where the car starts.</summary>
    StandingPlace Start { get; }

    /// <summary>Whether another place has the same shape, so that a car can stay where it is when the files are read again.</summary>
    bool HasSameShapeAs(IDrivingPlace other);
}

/// <summary>Where a car can stand.</summary>
/// <param name="Ground">The place on the ground below the middle of the car.</param>
/// <param name="Rotation">How the car is turned there.</param>
internal readonly record struct StandingPlace(Vector3 Ground, Quaternion Rotation);
