// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>What a <see cref="GroundMemory"/> knows about one place.</summary>
/// <param name="Depth">How far the ground is pressed down there, in units of the world.</param>
/// <param name="Rise">How far it was pushed up there, because something was pressed down beside it.</param>
/// <param name="Trodden">Where the grass lies to, as X and Z. The length is 0 for grass that stands and 1 for grass that lies flat.</param>
/// <param name="Stirred">How open the fog is there, from 0 for not at all to 1.</param>
public readonly record struct GroundMark(float Depth, float Rise, Vector2 Trodden, float Stirred);
