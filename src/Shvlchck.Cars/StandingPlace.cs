// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Cars;

/// <summary>Where a car can stand.</summary>
/// <param name="Ground">The place on the ground below the middle of the car.</param>
/// <param name="Rotation">How the car is turned there. A car that is not turned points to the far side, toward negative Z.</param>
public readonly record struct StandingPlace(Vector3 Ground, Quaternion Rotation);
