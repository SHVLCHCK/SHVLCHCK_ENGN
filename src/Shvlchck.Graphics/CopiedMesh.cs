// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>A mesh that stands at many places at once. Draw it with <see cref="Frame.Draw(in CopiedMesh)"/>.</summary>
/// <remarks>
/// Thousands of copies cost the processor about as much as a single mesh. They are always solid, so the mesh and the texture cannot have
/// see-through parts.
/// </remarks>
/// <param name="Mesh">The shape.</param>
/// <param name="Texture">The picture on the shape.</param>
/// <param name="Copies">Where the copies are, and how each one looks.</param>
public readonly record struct CopiedMesh(Mesh Mesh, Texture Texture, MeshCopies Copies)
{
    /// <summary>Gets how the copies bend in the <see cref="Wind"/>, or null for stiff ones.</summary>
    public Sway? Sway { get; init; }

    /// <summary>Gets the wind, or null for none.</summary>
    public Wind? Wind { get; init; }

    /// <summary>Gets how much light comes through from behind, from 0 for something solid to 1. About 0.4 is right for leaves.</summary>
    public float LightFromBehind { get; init; }

    /// <summary>Gets whether a light changes the copies. Without <see cref="Frame.UseLight"/> it makes no difference.</summary>
    public bool IsLit { get; init; } = true;

    /// <summary>Gets whether they throw a shadow.</summary>
    public bool ThrowsShadow { get; init; } = true;

    /// <summary>Gets the draw layer. A higher layer always covers a lower one, whatever their positions are.</summary>
    public int Layer { get; init; }
}
