// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One shape that the game asked to draw in one color.</summary>
/// <param name="Look">The color, and what of the shape is drawn.</param>
/// <param name="Texture">The texture that says where the shape is solid.</param>
/// <param name="Layer">Its draw layer.</param>
internal readonly record struct SilhouetteInstance(Silhouette Look, Texture Texture, int Layer)
{
    public bool IsMesh { get; init; }

    /// <summary>The mesh, when it is one.</summary>
    public MeshInstance Mesh { get; init; }

    /// <summary>The sprite, when it is one.</summary>
    public SpriteInstance Sprite { get; init; }

    public Vector3 Position => IsMesh ? Mesh.Position : Sprite.Center;

    public bool IsEdge => Look.Part is SilhouettePart.Edge or SilhouettePart.HiddenEdge;

    public bool HasPattern => Look.Pattern is not null && !IsEdge;

    public bool ShowsOnlyWhatIsHidden => Look.Part is SilhouettePart.HiddenEdge or SilhouettePart.HiddenInside;
}
