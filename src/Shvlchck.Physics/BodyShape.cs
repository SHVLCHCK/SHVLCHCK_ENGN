// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>What a <see cref="Body"/> is like: how heavy it is, and what it touches surfaces with.</summary>
public sealed record BodyShape
{
    /// <summary>Gets how heavy the body is. Any unit will do, as long as every shove uses the same one, such as kilograms.</summary>
    public required float Mass { get; init; }

    /// <summary>
    /// Gets the size of a solid box that is as hard to turn as the body. X goes from left to right, Y from bottom to top and Z from
    /// front to back. It touches nothing: only <see cref="Balls"/> do.
    /// </summary>
    public required Vector3 Size { get; init; }

    /// <summary>
    /// Gets the balls that touch surfaces. What is thinner than the space between two of them can get in there, so let them
    /// almost touch each other along each side that can hit something.
    /// </summary>
    public required IReadOnlyList<BodyBall> Balls { get; init; }

    /// <summary>
    /// Gets how rough the body is. The friction of the surface is multiplied by it, so 0 slides along everything, and 1 feels the
    /// surface as it is.
    /// </summary>
    public float Roughness { get; init; } = 1f;

    /// <summary>
    /// Gets how springy the body is, from 0 to 1. The bounciness of the surface is multiplied by it, so with 0 the body never
    /// bounces.
    /// </summary>
    public float Springiness { get; init; } = 1f;

    /// <exception cref="ArgumentException">Thrown when a number makes no sense, or when there are no balls.</exception>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfNotAboveZero(Mass, nameof(Mass));
        NumberCheck.ThrowIfNotAboveZero(Size.X, nameof(Size));
        NumberCheck.ThrowIfNotAboveZero(Size.Y, nameof(Size));
        NumberCheck.ThrowIfNotAboveZero(Size.Z, nameof(Size));
        NumberCheck.ThrowIfBelowZero(Roughness, nameof(Roughness));
        NumberCheck.ThrowIfNotShare(Springiness, nameof(Springiness));

        if (Balls is null || Balls.Count == 0)
        {
            throw new ArgumentException("A body needs at least one ball, or it would fall through everything.", nameof(Balls));
        }

        foreach (BodyBall ball in Balls)
        {
            NumberCheck.ThrowIfNotFinite(ball.Position, nameof(Balls));
            NumberCheck.ThrowIfNotAboveZero(ball.Radius, nameof(Balls));
        }
    }
}
