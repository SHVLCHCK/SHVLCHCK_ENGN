// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>
/// A rounded bar that is a fixed part of a <see cref="Body"/>. Only other bodies touch it. Without bars, two bodies that slide along
/// each other would catch on the gaps between their balls.
/// </summary>
/// <param name="Start">Where the middle of its one end is, seen from the middle of the body.</param>
/// <param name="End">Where the middle of its other end is. A bar whose ends are in the same place is a ball.</param>
/// <param name="Radius">The distance from the line between both places to its surface.</param>
public readonly record struct BodyBar(Vector3 Start, Vector3 End, float Radius);
