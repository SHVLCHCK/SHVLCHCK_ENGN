// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Cars;

/// <summary>How hard something pushed a car.</summary>
/// <param name="Strength">How much it changed the speed of the car, in meters per second. 0 means that there was no hit.</param>
/// <param name="Push">The direction in which it pushed the car, with the length 1. Without a hit, it is 0.</param>
public readonly record struct Hit(float Strength, Vector3 Push);
