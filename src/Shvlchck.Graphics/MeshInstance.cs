// 261230_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A mesh at one place in the world. Draw it with <see cref="Frame.Draw(in MeshInstance)"/>.</summary>
/// <param name="Mesh">The shape.</param>
/// <param name="Texture">The picture on the shape.</param>
public readonly record struct MeshInstance(Mesh Mesh, Texture Texture)
{
    /// <summary>Creates a mesh that has only the color of its material, without a texture.</summary>
    /// <param name="mesh">The shape.</param>
    /// <param name="material">What it is made of.</param>
    /// <exception cref="ArgumentNullException">Thrown when one of the two is missing.</exception>
    public MeshInstance(Mesh mesh, Material material)
        : this(mesh ?? throw new ArgumentNullException(nameof(mesh)), mesh.Device.White)
    {
        ArgumentNullException.ThrowIfNull(material);
        Material = material;
    }

    /// <summary>Gets what the mesh is made of, or null for a dull thing with the colors of its texture.</summary>
    /// <remarks>
    /// A <see cref="Silhouette"/> and a <see cref="Guise"/> show only the texture. A mesh without a material is drawn exactly as before there were
    /// any.
    /// </remarks>
    public Material? Material { get; init; }

    /// <summary>Gets where the center of the mesh is. X points right, Y points up and Z points toward the viewer.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets how the mesh is turned.</summary>
    public Quaternion Rotation { get; init; } = Quaternion.Identity;

    /// <summary>Gets how much larger the mesh is in each of its own directions. No part can be below 0.</summary>
    public Vector3 Scale { get; init; } = Vector3.One;

    /// <summary>Gets the color that the mesh is multiplied by. White changes nothing, and a lower alpha fades it.</summary>
    public Color Tint { get; init; } = Color.White;

    /// <summary>Gets whether a light changes the mesh. Without <see cref="Frame.UseLight"/> it makes no difference.</summary>
    /// <remarks>
    /// Turn it off for something that glows. The mesh then has its own colors, throws no shadow and shows none.
    /// </remarks>
    public bool IsLit { get; init; } = true;

    /// <summary>Gets whether a haze changes the mesh. Without <see cref="Frame.UseHaze"/> it makes no difference.</summary>
    /// <remarks>Turn it off for what belongs to the sky, such as clouds.</remarks>
    public bool HasHaze { get; init; } = true;

    /// <summary>Gets how much light the mesh gives off by itself, in a picture with <see cref="Frame.UseBrightLight"/>. 0 is none.</summary>
    /// <remarks>
    /// With 1, it has the color of its texture even in the dark. Glowing metal has about 5, and more than that looks white. It does not
    /// light other things.
    /// </remarks>
    public float OwnLight { get; init; }

    /// <summary>Gets whether it is ground that shows the marks of a <see cref="GroundMemory"/>. Without <see cref="Frame.UseGroundMemory"/> it makes no difference.</summary>
    /// <remarks>
    /// Marks lie only on what faces up and takes the light. They change neither the shape of the mesh nor its outline. Glass and things that are
    /// flat in 2D show none.
    /// </remarks>
    public GroundMarks Marks { get; init; }

    /// <summary>
    /// Gets whether it is drawn before all other see-through things of its layer, for a shadow or a sign that lies on the ground below everybody.
    /// Those that say so cover each other in the order in which they were drawn. What is solid still hides them.
    /// </summary>
    public bool IsBelowOthers { get; init; }

    /// <summary>Gets the draw layer. A higher layer always covers a lower one, whatever their positions are.</summary>
    public int Layer { get; init; }
}
