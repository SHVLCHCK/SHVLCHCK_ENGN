// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>
/// A triangle of a road or of the land beside it, for the physics and for the picture. Its corners run counterclockwise, seen from its
/// front.
/// </summary>
/// <param name="First">The first corner.</param>
/// <param name="Second">The second corner.</param>
/// <param name="Third">The third corner.</param>
/// <param name="Surface">The name of the surface that it is made of. What it means is up to the game.</param>
/// <param name="IsDark">Whether it is in a dark band. The edges of a road and its walls have them.</param>
public readonly record struct LandTriangle(Vector3 First, Vector3 Second, Vector3 Third, string Surface, bool IsDark);
