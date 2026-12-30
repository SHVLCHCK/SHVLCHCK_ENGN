// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>One command for the graphics card: many sprites that share a texture, many paintings or patterns, one mesh, or one place that bends the picture.</summary>
/// <param name="Kind">What to draw.</param>
/// <param name="First">The place of the first sprite, painting or pattern in the drawing order of its kind, or the place of the other thing in the draw list.</param>
/// <param name="Count">The number of sprites, paintings or patterns, or 1 for anything else.</param>
/// <param name="ClearsDepth">True when this layer has to cover the solid meshes of the layers below it.</param>
internal record struct DrawBatch(DrawKind Kind, int First, int Count, bool ClearsDepth)
{
    /// <summary>True when at least one of the sprites is upright. Only those throw a shadow.</summary>
    public bool HasUprightSprites { get; set; }

    /// <summary>True when the sprites or paintings take the light of the world. All of a batch do, or none.</summary>
    public bool IsLit { get; init; }

    /// <summary>True when the paintings lie on what is solid there, or the patterns cover balls. All of a batch do, or none.</summary>
    public bool IsOnSurface { get; init; }

    /// <summary>
    /// True for glass, and for water or something that bends the picture when it is the first one after other things. The next ones of the same
    /// kind can use the same picture.
    /// </summary>
    public bool NeedsPictureBehind { get; init; }
}
