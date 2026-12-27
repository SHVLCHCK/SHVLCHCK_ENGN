// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>One of the balls that a <see cref="Body"/> touches surfaces with. It never moves within the body.</summary>
/// <param name="Position">Where its center is, seen from the middle of the body.</param>
/// <param name="Radius">The distance from its center to its surface.</param>
public readonly record struct BodyBall(Vector3 Position, float Radius);
