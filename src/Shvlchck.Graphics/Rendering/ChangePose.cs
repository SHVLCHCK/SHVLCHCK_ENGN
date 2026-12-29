// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>A change from one picture to the next, as the game gave it to the frame.</summary>
/// <param name="Before">The old picture.</param>
/// <param name="Look">What the change looks like.</param>
/// <param name="Share">How far it has come, from 0 to below 1.</param>
internal readonly record struct ChangePose(Texture Before, ChangeLook Look, float Share);
