// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A pattern on the shape of a sprite or a mesh, such as frost on a figure that froze. It sticks to the figure when that moves.</summary>
/// <remarks><see cref="MixedPattern.Repeat"/> is how often it comes in one unit of the world. The mask makes no difference.</remarks>
/// <param name="Pattern">What it shows. <see cref="MixedPattern.Fill"/> is how much of the color is between its lines.</param>
public readonly record struct SilhouettePattern(MixedPattern Pattern)
{
    /// <summary>Gets the color where the pattern is brightest.</summary>
    public Color HotColor { get; init; } = Color.White;

    /// <summary>Gets how much it gives light by itself, from 0 for the light of the world to 1.</summary>
    /// <remarks>In a world with depth, all of the shape gets the same light, without shadows.</remarks>
    public float Heat { get; init; } = 1f;

    /// <summary>Gets how much time went by, in seconds. The pattern moves with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1 that makes this one look different from others.</summary>
    public float Chance { get; init; }

    /// <summary>
    /// Gets the middle of the whole figure, or null for that of the sprite or mesh. Give all sprites of a figure the same, so that the pattern
    /// goes on from one to the next and grows over all of them together.
    /// </summary>
    public Vector3? Center { get; init; }

    /// <summary>Gets how far it is from the middle of the figure to its top, in units of the world. The pattern grows over this way.</summary>
    public float Reach { get; init; } = 0.75f;

    /// <summary>Gets how it is drawn. The outline makes no difference. On a pixelated texture, the pattern has the pixels of that one.</summary>
    public PaintingLook Look { get; init; }

    internal void ThrowIfImpossible()
    {
        Pattern.ThrowIfImpossible();
        NumberCheck.ThrowIfNotPart(Heat, nameof(Heat));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotFinite(Chance, nameof(Chance));
        NumberCheck.ThrowIfNotFinite(Center ?? Vector3.Zero, nameof(Center));
        NumberCheck.ThrowIfNotAboveZero(Reach, nameof(Reach));
        Look.ThrowIfImpossible();
    }
}
