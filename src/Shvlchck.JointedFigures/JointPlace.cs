// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.JointedFigures;

/// <summary>Where a joint is, in the figure's own units: X points forward, Y up and Z to its right.</summary>
/// <param name="Place">Its place. The figure stands at 0, 0, 0.</param>
/// <param name="Turn">How it is turned.</param>
public readonly record struct JointPlace(Vector3 Place, Quaternion Turn);
