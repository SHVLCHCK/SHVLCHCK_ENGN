// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What all things in a guise on one frame need to know.</summary>
/// <param name="Camera">The camera.</param>
/// <param name="PictureHeight">How many pixels the picture is high.</param>
/// <param name="HasLight">Whether the world has a light.</param>
/// <param name="HasHaze">Whether the world has a haze that can be seen.</param>
internal readonly record struct GuiseSurroundings(CameraPose Camera, float PictureHeight, bool HasLight, bool HasHaze);
