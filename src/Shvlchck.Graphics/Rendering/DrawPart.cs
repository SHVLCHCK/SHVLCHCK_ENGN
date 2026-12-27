// 261227_code
// 261227_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>Neighbors in a <see cref="DrawPlan"/> that are drawn on the same picture.</summary>
/// <param name="FirstBatch">The place of the first command.</param>
/// <param name="BatchCount">How many commands there are.</param>
/// <param name="DepthClearCount">How many of them clear the depth, which needs a new pass.</param>
internal readonly record struct DrawPart(int FirstBatch, int BatchCount, int DepthClearCount);
