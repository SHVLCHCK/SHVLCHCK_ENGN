// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Where one copy of a mesh is, and how it differs from the others. Put many of them into <see cref="MeshCopies"/>.</summary>
/// <param name="Position">Where the center of the mesh is.</param>
public readonly record struct MeshCopy(Vector3 Position)
{
    /// <summary>Gets how the copy is turned.</summary>
    public Quaternion Rotation { get; init; } = Quaternion.Identity;

    /// <summary>Gets how much larger it is in each of its own directions. No part can be below 0.</summary>
    public Vector3 Scale { get; init; } = Vector3.One;

    /// <summary>Gets the color that it is multiplied by. White changes nothing. The alpha makes no difference.</summary>
    public Color Tint { get; init; } = Color.White;

    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotFinite(Scale, nameof(Scale));
        NumberCheck.ThrowIfNotRotation(Rotation, nameof(Rotation));

        if (Scale.X < 0f || Scale.Y < 0f || Scale.Z < 0f)
        {
            throw new ArgumentException($"The scale of a copy is {Scale}, but no part of it can be below 0, because that turns a mesh inside out.");
        }
    }
}
