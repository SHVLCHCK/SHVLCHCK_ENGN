// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>One command for the graphics card: many sprites that share a texture, one mesh, or one place that bends the picture.</summary>
/// <param name="Kind">What to draw.</param>
/// <param name="First">The place of the first sprite in the drawing order, or the place of the other thing in the draw list.</param>
/// <param name="Count">The number of sprites, or 1 for anything else.</param>
/// <param name="ClearsDepth">True when this layer has to cover the solid meshes of the layers below it.</param>
internal record struct DrawBatch(DrawKind Kind, int First, int Count, bool ClearsDepth)
{
    /// <summary>True when at least one of the sprites is upright. Only those throw a shadow.</summary>
    public bool HasUprightSprites { get; set; }

    /// <summary>True when the sprites take the light of the world. All of a batch do, or none.</summary>
    public bool HasLitSprites { get; init; }

    /// <summary>True for something that bends the picture and is the first one after other things. The next ones can use the same picture.</summary>
    public bool NeedsPictureBehind { get; init; }
}
