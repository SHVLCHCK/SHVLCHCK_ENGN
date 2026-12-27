// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A triangle of a road or of the land beside it. Its corners run counterclockwise, seen from its front.</summary>
/// <param name="Surface">The name of the surface that it is made of.</param>
/// <param name="IsDark">Whether it is in a dark band. The bands show how fast one drives.</param>
internal readonly record struct LandTriangle(Vector3 First, Vector3 Second, Vector3 Third, string Surface, bool IsDark);

/// <summary>A road and everything beside it, ready for the physics and the picture.</summary>
/// <param name="Line">The middle line of the road.</param>
/// <param name="Ground">The road, its edges and the ground. Together they have no hole.</param>
/// <param name="Walls">The walls beside the road, the buildings and the fence around the land.</param>
/// <param name="LowestHeight">The height of the lowest ground.</param>
internal sealed record Land(
    RoadLine Line, IReadOnlyList<LandTriangle> Ground, IReadOnlyList<LandTriangle> Walls, float LowestHeight);
