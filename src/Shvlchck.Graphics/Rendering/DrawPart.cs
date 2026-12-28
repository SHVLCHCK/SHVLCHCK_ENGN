// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>Neighbors in a <see cref="DrawPlan"/> that are drawn on the same picture.</summary>
/// <param name="FirstBatch">The place of the first command.</param>
/// <param name="BatchCount">How many commands there are.</param>
internal readonly record struct DrawPart(int FirstBatch, int BatchCount);
