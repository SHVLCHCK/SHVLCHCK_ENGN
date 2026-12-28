// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What a <see cref="DrawItem"/> or a <see cref="DrawBatch"/> draws.</summary>
internal enum DrawKind : byte
{
    Sprite,

    /// <summary>A mesh without see-through parts, which hides what is behind it.</summary>
    SolidMesh,

    /// <summary>A mesh with see-through parts, which is mixed with what is behind it.</summary>
    SeeThroughMesh,

    /// <summary>Something that bends the picture behind it.</summary>
    Bend,

    /// <summary>Something that the graphics card paints with a formula, such as a cloud.</summary>
    Painting,
}

/// <summary>One thing that the game asked to draw.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Index">Its place among the sprites, the meshes, the bends or the paintings of the frame.</param>
/// <param name="Layer">Its draw layer.</param>
/// <param name="IsLit">Whether it is a sprite or a painting that takes the light of the world. A mesh knows that itself.</param>
internal readonly record struct DrawItem(DrawKind Kind, int Index, int Layer, bool IsLit = false);
