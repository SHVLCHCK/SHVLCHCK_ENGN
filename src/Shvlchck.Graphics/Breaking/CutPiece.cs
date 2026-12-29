// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Breaking;

/// <summary>One solid piece of a mesh.</summary>
/// <param name="Data">Its shape around its own middle.</param>
/// <param name="Center">Where its middle is, seen from the center of the whole mesh.</param>
/// <param name="Volume">How large it is.</param>
internal sealed record CutPiece(MeshData Data, Vector3 Center, float Volume);
