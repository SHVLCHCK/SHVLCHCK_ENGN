// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What the looks of the whole picture were like when the game gave them to the frame.</summary>
/// <param name="Uniforms">The numbers for the shader.</param>
/// <param name="CoversScreen">Whether texts and menus change too.</param>
internal readonly record struct PictureLooksPose(PictureLooksUniforms Uniforms, bool CoversScreen);
