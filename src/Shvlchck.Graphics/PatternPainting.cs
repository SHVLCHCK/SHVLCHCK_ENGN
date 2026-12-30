// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>
/// A <see cref="MixedPattern"/> on something flat, such as a magic circle or a portal, on a ball, such as a shield, or on a band, such as a beam.
/// Draw it with <see cref="Frame.Draw(in PatternPainting)"/> or <see cref="Frame.Draw(in PatternPainting, ReadOnlySpan{RibbonPoint})"/>.
/// </summary>
/// <remarks>It hides nothing, and solid things in front of it hide it. It does not take the light of the world.</remarks>
/// <param name="Pattern">What it shows.</param>
/// <param name="Size">How wide and high it is, in units of the world. A ball is as large as its width. A band does not use it.</param>
public readonly record struct PatternPainting(MixedPattern Pattern, Vector2 Size)
{
    /// <summary>Gets where its center is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets how far it is turned, in radians and counterclockwise. A ball turns around its upright axis. The pixels of pixel art stay straight.</summary>
    public float Rotation { get; init; }

    /// <summary>Gets which way it faces.</summary>
    public SpriteFacing Facing { get; init; } = SpriteFacing.Camera;

    /// <summary>Gets whether it lies on the ground, where its top points away from the positive Z direction. It then faces nothing.</summary>
    public bool LiesOnGround { get; init; }

    /// <summary>Gets which way it looks when it stands like a wall or hangs on one, or null for something that is not a wall.</summary>
    /// <remarks>With a flat camera, a wall is seen at a slant, because it would only be a line otherwise.</remarks>
    public Vector3? WallDirection { get; init; }

    /// <summary>Gets whether it covers a ball. One sees its front and, weaker, its back.</summary>
    public bool IsBall { get; init; }

    /// <summary>Gets the color. Its alpha is how much of it is seen.</summary>
    public Color Color { get; init; } = Color.White;

    /// <summary>Gets the color where the pattern is brightest.</summary>
    public Color HotColor { get; init; } = Color.White;

    /// <summary>Gets how much it gives light by itself, from 0 to 1.</summary>
    public float Heat { get; init; } = 1f;

    /// <summary>Gets how bright its own light is. More than 1 counts only in a picture with <see cref="BrightLight"/>.</summary>
    public float Brightness { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around it is, from 0 for none to 1. It needs <see cref="WorldEffects"/> or <see cref="BrightLight"/>.</summary>
    public float Halo { get; init; }

    /// <summary>Gets how much light covers what is behind it, from 0 for not at all, as real light, to 1 for fully.</summary>
    public float LightCover { get; init; } = 0.5f;

    /// <summary>Gets how much time went by, in seconds. The pattern moves with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1 that makes this one look different from others.</summary>
    public float Chance { get; init; }

    /// <summary>
    /// Gets how far from the ground and other solid things its edge glows, in units of the world, or 0 for no such glow. With a flat camera, it
    /// also needs <see cref="GroundHeight"/>.
    /// </summary>
    public float GroundGlow { get; init; }

    /// <summary>Gets how high the ground is, or null when there is none. Below it, nothing is painted. Only a flat camera needs it.</summary>
    public float? GroundHeight { get; init; }

    /// <summary>
    /// Gets how far something solid must be behind it so that it is seen fully, in units of the world. So it fades where it meets the ground.
    /// 0 lets the ground cut it off. It needs a perspective camera.
    /// </summary>
    public float Softness { get; init; }

    /// <summary>Gets where it was hit.</summary>
    public PatternHits Hits { get; init; }

    /// <summary>Gets how it is drawn. The outline makes no difference.</summary>
    public PaintingLook Look { get; init; }

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    /// <summary>Gives a place near the painting as <see cref="PatternHits.Add"/> wants it.</summary>
    /// <param name="place">The place in the world, or in the picture for a flat camera. For a ball, it can be inside or outside.</param>
    /// <param name="isFlatWorld">Whether the camera is a flat one. The place is then on the front of a ball.</param>
    public Vector3 FindHitPlace(Vector3 place, bool isFlatWorld)
    {
        const float NearestToEdge = 0.92f;
        const float Smallest = 0.0001f;
        Vector3 way = place - Position;
        Vector2 half = Vector2.Max(Size / 2f, new Vector2(Smallest));

        if (IsBall)
        {
            if (!isFlatWorld)
            {
                return way.LengthSquared() < Smallest * Smallest ? Vector3.UnitY : Vector3.Normalize(way);
            }

            Vector2 seen = new Vector2(way.X, way.Y) / half.X;
            seen *= MathF.Min(NearestToEdge / MathF.Max(seen.Length(), Smallest), 1f);
            return new Vector3(seen, MathF.Sqrt(1f - seen.LengthSquared()));
        }

        Vector2 found = new(way.X, way.Y);

        if (WallDirection is Vector3 looks && isFlatWorld)
        {
            float side = looks.X < 0f ? -1f : 1f;
            float across = way.X / (PatternInstance.SlantOfWall.X * side);
            found = new Vector2(across, way.Y - (across * PatternInstance.SlantOfWall.Y * side));
        }
        else if (WallDirection is not null || (LiesOnGround && !isFlatWorld))
        {
            (Vector3 right, Vector3 up) = PatternInstance.FindDirections(this, default);
            found = new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, up));
        }

        return new Vector3(Vector2.Clamp(found / half, -Vector2.One, Vector2.One), 0f);
    }

    internal void ThrowIfImpossible()
    {
        Pattern.ThrowIfImpossible();
        NumberCheck.ThrowIfBelowZero(Size.X, nameof(Size));
        NumberCheck.ThrowIfBelowZero(Size.Y, nameof(Size));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotFinite(Rotation, nameof(Rotation));
        NumberCheck.ThrowIfNotPart(Heat, nameof(Heat));
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        NumberCheck.ThrowIfNotPart(LightCover, nameof(LightCover));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotFinite(Chance, nameof(Chance));
        NumberCheck.ThrowIfBelowZero(GroundGlow, nameof(GroundGlow));
        NumberCheck.ThrowIfNotFinite(GroundHeight ?? 0f, nameof(GroundHeight));
        NumberCheck.ThrowIfBelowZero(Softness, nameof(Softness));
        Look.ThrowIfImpossible();

        if (WallDirection is Vector3 direction)
        {
            NumberCheck.ThrowIfNotDirection(direction, nameof(WallDirection));
        }
    }
}
