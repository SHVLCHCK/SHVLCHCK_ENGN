// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where a picture of the surroundings was taken.</summary>
/// <param name="Place">The place.</param>
/// <param name="RoomFrom">The lowest corner of the room, or null when what is around is far away.</param>
/// <param name="RoomTo">The highest corner of the room, or null too.</param>
internal readonly record struct SurroundingsPose(Vector3 Place, Vector3? RoomFrom, Vector3? RoomTo);
