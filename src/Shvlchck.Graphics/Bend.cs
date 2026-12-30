// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>A place that bends the picture behind it, such as hot air or the ring of a blast. Draw it with <see cref="Frame.Draw(in Bend)"/>.</summary>
/// <remarks>
/// It always faces the camera, and bends everything on its draw layer and on those below. With a perspective camera, solid things in front
/// of it stay as they are. It never shows anything from beyond the edge of the picture.
/// </remarks>
/// <param name="Shape">How it bends.</param>
/// <param name="Size">How wide and high it is, in units of the world.</param>
public readonly record struct Bend(BendShape Shape, Vector2 Size)
{
    /// <summary>Gets where its center is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets how far the picture moves where it bends the most, in units of the world. 0 bends nothing.</summary>
    public float Strength { get; init; } = 0.1f;

    /// <summary>Gets how wide the ring of <see cref="BendShape.Ring"/> is, as a part of the way from its center to its edge.</summary>
    public float RingWidth { get; init; } = 0.4f;

    /// <summary>Gets how long the waves of <see cref="BendShape.Heat"/> are, in units of the world.</summary>
    public float WaveLength { get; init; } = 0.5f;

    /// <summary>Gets how much time went by, in seconds. The waves of <see cref="BendShape.Heat"/> move with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets how large a pixel of the art is, in units of the world, or 0 for a smooth picture.</summary>
    /// <remarks>In pixel art, every pixel of the art moves by a whole number of them. With 16 pixels in a unit, this is 1/16.</remarks>
    public float PixelSize { get; init; }

    /// <summary>Gets the draw layer. It is drawn after everything else on its layer.</summary>
    public int Layer { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotFinite(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotPart(RingWidth, nameof(RingWidth));
        NumberCheck.ThrowIfNotAboveZero(WaveLength, nameof(WaveLength));
        NumberCheck.ThrowIfBelowZero(PixelSize, nameof(PixelSize));
        NumberCheck.ThrowIfBelowZero(Size.X, nameof(Size));
        NumberCheck.ThrowIfBelowZero(Size.Y, nameof(Size));
    }
}

/// <summary>How a <see cref="Bend"/> moves what is behind it.</summary>
public enum BendShape
{
    /// <summary>Waves that rise and swing to the sides, strongest near the bottom, like the air above a fire.</summary>
    Heat,

    /// <summary>A ring at the edge, like a lens. Let it grow for a blast.</summary>
    Ring,
}
