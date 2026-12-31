// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>
/// The person or animal that a <see cref="Sprite"/> is a part of, for figures whose arms and legs are sprites of their own. Give the same one to all
/// parts.
/// </summary>
/// <remarks>
/// The parts then count as one thing. They cover each other in the order in which the game draws them, and two people who stand close together never mix
/// their arms and legs. Their shadow is that of the whole figure, and no part throws a shadow on another.
/// </remarks>
/// <param name="StandsAt">Where the whole figure stands, in the world. This place decides what is in front of what.</param>
/// <param name="Width">About how wide the whole figure is with everything that it holds, in units of the world.</param>
public readonly record struct SpriteFigure(Vector3 StandsAt, float Width)
{
    /// <summary>
    /// Gets how many times as high the picture of each part becomes, after the part was turned. It is for upright figures that a camera sees from above:
    /// use <see cref="Camera.GetUprightStretch"/> here, and for how high the parts are above the ground.
    /// </summary>
    /// <remarks>A larger <see cref="Sprite.Size"/> does the same only for a sprite that is not turned.</remarks>
    public float Stretch { get; init; } = 1f;

    /// <exception cref="ArgumentException">
    /// Thrown when a number is not possible.
    /// </exception>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(StandsAt, nameof(StandsAt));
        NumberCheck.ThrowIfNotAboveZero(Width, nameof(Width));
        NumberCheck.ThrowIfNotAboveZero(Stretch, nameof(Stretch));
    }
}
