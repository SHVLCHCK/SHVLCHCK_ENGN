// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>The shape of a sprite or a mesh in one color, such as for a figure that flashes white when it is hit, or an outline around it.</summary>
/// <remarks>
/// Draw it with <see cref="Frame.Draw(in Silhouette, in Sprite)"/> or <see cref="Frame.Draw(in Silhouette, in MeshInstance)"/>, beside the thing
/// itself. It shines by itself, so it has the same color at night, and no haze changes it.
/// </remarks>
/// <param name="Color">The color. Less alpha lets more of what is behind it through.</param>
public readonly record struct Silhouette(Color Color)
{
    /// <summary>Gets what of the shape is drawn.</summary>
    public SilhouettePart Part { get; init; }

    /// <summary>
    /// Gets how wide an edge is, in units of the world. It is never thinner than a pixel of the picture, and in pixel art always whole pixels of
    /// the art. The inside does not use it.
    /// </summary>
    public float Width { get; init; } = 0.05f;

    /// <summary>
    /// Gets how far in front of it something solid must be to hide it, in units of the world. Choose about half the size of the figure, or its
    /// own arm would hide it. Only <see cref="SilhouettePart.HiddenEdge"/> and <see cref="SilhouettePart.HiddenInside"/> use it.
    /// </summary>
    public float HiddenFrom { get; init; } = 0.5f;

    /// <summary>Gets a pattern on the shape, or null for one plain color. An edge does not have one.</summary>
    public SilhouettePattern? Pattern { get; init; }

    internal void ThrowIfImpossible()
    {
        Pattern?.ThrowIfImpossible();
        NumberCheck.ThrowIfBelowZero(Width, nameof(Width));
        NumberCheck.ThrowIfBelowZero(HiddenFrom, nameof(HiddenFrom));

        if (!Enum.IsDefined(Part))
        {
            throw new ArgumentException($"The part is {Part}, but it must be one of the names of SilhouettePart.", nameof(Part));
        }
    }
}

/// <summary>What a <see cref="Silhouette"/> draws.</summary>
public enum SilhouettePart
{
    /// <summary>All of the shape. Draw it after the thing itself, which it covers.</summary>
    Inside,

    /// <summary>
    /// A line around the shape. For a figure of several sprites, draw the lines of all of them before the sprites. A mesh must be closed, such as
    /// a box, and where one mesh is in front of another, there is a line between them.
    /// </summary>
    Edge,

    /// <summary>
    /// All of the shape where something solid is in front of it. With <see cref="HiddenEdge"/>, it shows a figure behind a wall. Draw the edges of
    /// all parts of a figure first, and then their insides.
    /// </summary>
    HiddenInside,

    /// <summary>A line around the shape where something solid is in front of it. Only meshes and the depth between them hide something.</summary>
    HiddenEdge,
}
