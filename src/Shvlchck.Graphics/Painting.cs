// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// Something soft that the graphics card paints by itself, without a texture: a cloud of smoke or fire, a glow, a ring or a star. Draw it
/// with <see cref="Frame.Draw(in Painting)"/>.
/// </summary>
/// <remarks>It hides nothing, and solid things in front of it hide it.</remarks>
/// <param name="Pattern">What it shows.</param>
/// <param name="Size">How wide and high it is, in units of the world.</param>
public readonly record struct Painting(PaintingPattern Pattern, Vector2 Size)
{
    /// <summary>Gets where its center is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets how far it is turned, in radians and counterclockwise. The pixels of pixel art stay straight.</summary>
    public float Rotation { get; init; }

    /// <summary>Gets which way it faces.</summary>
    public SpriteFacing Facing { get; init; } = SpriteFacing.Camera;

    /// <summary>Gets whether it lies on the ground, where its top points away from the positive Z direction. It then faces nothing.</summary>
    public bool LiesOnGround { get; init; }

    /// <summary>Gets the color, which is that of the smoke for a cloud and that of the edge for the others. Its alpha is how much of it is seen.</summary>
    public Color Color { get; init; } = Color.White;

    /// <summary>Gets the color of the fire in a cloud where it is not hottest. The others do not use it.</summary>
    public Color GlowColor { get; init; } = Color.White;

    /// <summary>Gets the color where it is hottest or brightest.</summary>
    public Color HotColor { get; init; } = Color.White;

    /// <summary>
    /// Gets how much of it is fire, from 0 for smoke to 1. For the others, it is how much they give light by themselves. What does not shine
    /// takes the light of the world.
    /// </summary>
    public float Heat { get; init; }

    /// <summary>Gets how bright its own light is. More than 1 counts only in a picture with <see cref="BrightLight"/>.</summary>
    public float Brightness { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around it is, from 0 for none to 1. It needs <see cref="WorldEffects"/> or <see cref="BrightLight"/>.</summary>
    public float Halo { get; init; }

    /// <summary>Gets how much light covers what is behind it, from 0 for not at all, as real light, to 1 for fully.</summary>
    public float LightCover { get; init; } = 0.5f;

    /// <summary>Gets how much of it is worn off, from 0 to 1. A cloud and a ring get holes, and a star gets smaller.</summary>
    public float Wear { get; init; }

    /// <summary>
    /// Gets how ragged a cloud is, from 0 to 1, how wide a ring is, as a part of the way to its center, or how many rays a star has.
    /// </summary>
    public float Detail { get; init; } = 0.5f;

    /// <summary>Gets how much time went by, in seconds. The lumps of a cloud roll with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1 that makes this one look different from others.</summary>
    public float Chance { get; init; }

    /// <summary>
    /// Gets how far something solid must be behind it so that it is seen fully, in units of the world. So it fades where it meets the ground.
    /// 0 lets the ground cut it off. It needs a perspective camera.
    /// </summary>
    public float Softness { get; init; }

    /// <summary>Gets whether it takes the light of the world, as <see cref="Sprite.IsLit"/>. Without that, light comes from above.</summary>
    public bool IsLit { get; init; }

    /// <summary>Gets how it is drawn.</summary>
    public PaintingLook Look { get; init; }

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfBelowZero(Size.X, nameof(Size));
        NumberCheck.ThrowIfBelowZero(Size.Y, nameof(Size));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotFinite(Rotation, nameof(Rotation));
        NumberCheck.ThrowIfNotPart(Heat, nameof(Heat));
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        NumberCheck.ThrowIfNotPart(LightCover, nameof(LightCover));
        NumberCheck.ThrowIfNotPart(Wear, nameof(Wear));
        NumberCheck.ThrowIfBelowZero(Detail, nameof(Detail));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotFinite(Chance, nameof(Chance));
        NumberCheck.ThrowIfBelowZero(Softness, nameof(Softness));
        Look.ThrowIfImpossible();
    }
}
