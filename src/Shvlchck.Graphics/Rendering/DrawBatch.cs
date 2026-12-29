// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>One command for the graphics card: many sprites that share a texture, many paintings, one mesh, or one place that bends the picture.</summary>
/// <param name="Kind">What to draw.</param>
/// <param name="First">The place of the first sprite or painting in the drawing order of its kind, or the place of the other thing in the draw list.</param>
/// <param name="Count">The number of sprites or paintings, or 1 for anything else.</param>
/// <param name="ClearsDepth">True when this layer has to cover the solid meshes of the layers below it.</param>
internal record struct DrawBatch(DrawKind Kind, int First, int Count, bool ClearsDepth)
{
    /// <summary>True when at least one of the sprites is upright. Only those throw a shadow.</summary>
    public bool HasUprightSprites { get; set; }

    /// <summary>True when the sprites or paintings take the light of the world. All of a batch do, or none.</summary>
    public bool IsLit { get; init; }

    /// <summary>True when the paintings lie on what is solid there. All of a batch do, or none.</summary>
    public bool IsOnSurface { get; init; }

    /// <summary>True for something that bends the picture and is the first one after other things. The next ones can use the same picture.</summary>
    public bool NeedsPictureBehind { get; init; }
}
