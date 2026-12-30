// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What a <see cref="DrawPlan"/> looks for to know whether something shines by itself.</summary>
internal enum GlowSearch
{
    /// <summary>Nothing, because glow makes no difference on this frame.</summary>
    None,

    Sprites,

    /// <summary>Meshes too, which can shine only in bright light.</summary>
    SpritesAndMeshes,
}
