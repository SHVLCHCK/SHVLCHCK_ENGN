// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>A shape that something presses into the ground. Give it to <see cref="GroundMemory.Press"/>.</summary>
/// <remarks>Create it with <see cref="Foot"/>, <see cref="Wheel"/> or <see cref="Round"/>.</remarks>
public readonly record struct GroundPress
{
    /// <summary>The usual shoe is 2.6 times as long as it is wide.</summary>
    private const float WidthOfFoot = 1f / 2.6f;

    private readonly GroundShape shape;

    /// <summary>For a foot, the middle. For the others, where the way begins.</summary>
    private readonly Vector2 from;
    private readonly Vector2 to;

    /// <summary>Where it goes, with a length of 1, or 0 for something that only stands there.</summary>
    private readonly Vector2 direction;

    /// <summary>Half of the width of a wheel or a round thing, and the length of a foot.</summary>
    private readonly float size;

    /// <summary>1 for a right foot and -1 for a left one. For a wheel, how far it had rolled where the way begins.</summary>
    private readonly float detail;

    private GroundPress(GroundShape shape, Vector2 from, Vector2 to, Vector2 way, float size, float detail)
    {
        this.shape = shape;
        this.from = from;
        this.to = to;
        this.size = size;
        this.detail = detail;
        float length = way.Length();
        direction = length > 0f ? way / length : Vector2.Zero;
    }

    /// <summary>Gets how deep it is pressed in, in units of the world. 0 leaves the ground as it is and only lays the grass down.</summary>
    public float Depth { get; init; } = 0.05f;

    /// <summary>Gets how flat it lays the grass, from 0 for not at all to 1.</summary>
    public float Flattens { get; init; } = 1f;

    /// <summary>The smallest box around it, from the corner with the smallest X and Z.</summary>
    internal (Vector2 Low, Vector2 High) Bounds
    {
        get
        {
            Vector2 reach = new(shape == GroundShape.Foot ? size * 0.6f : size);
            return (Vector2.Min(from, to) - reach, Vector2.Max(from, to) + reach);
        }
    }

    /// <summary>The print of a shoe or a paw that is longer than wide.</summary>
    /// <param name="place">The X and Z of its middle.</param>
    /// <param name="direction">Where the toes point to. Its length makes no difference.</param>
    /// <param name="length">How long it is. A shoe of a grown person has 0.3.</param>
    /// <param name="isLeft">Whether it is the left one.</param>
    public static GroundPress Foot(Vector2 place, Vector2 direction, float length, bool isLeft)
    {
        return new GroundPress(GroundShape.Foot, place, place, direction, length, isLeft ? -1f : 1f);
    }

    /// <summary>The track of a wheel along a straight way. Many short ones make a bend.</summary>
    /// <param name="from">The X and Z where the way begins, which is where the last one ended.</param>
    /// <param name="to">The X and Z where the way ends.</param>
    /// <param name="width">How wide the wheel is.</param>
    /// <param name="rolled">How far the wheel had rolled in all when it was at the first place. The bars of its tread go on evenly with it.</param>
    public static GroundPress Wheel(Vector2 from, Vector2 to, float width, float rolled = 0f)
    {
        return new GroundPress(GroundShape.Wheel, from, to, to - from, width / 2f, rolled);
    }

    /// <summary>The trace of something round, such as a ball that rolls, or of a body that goes through grass.</summary>
    /// <param name="from">The X and Z where the way begins. For something that only lies there, both places are the same.</param>
    /// <param name="to">The X and Z where the way ends.</param>
    /// <param name="radius">How wide the trace is to each side.</param>
    public static GroundPress Round(Vector2 from, Vector2 to, float radius)
    {
        return new GroundPress(GroundShape.Round, from, to, to - from, radius, detail: 0f);
    }

    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    internal void ThrowIfImpossible()
    {
        if (shape == GroundShape.None)
        {
            throw new ArgumentException("The press has no shape. Create it with GroundPress.Foot, GroundPress.Wheel or GroundPress.Round.", "press");
        }

        NumberCheck.ThrowIfNotFinite(from, nameof(from));
        NumberCheck.ThrowIfNotFinite(to, nameof(to));
        NumberCheck.ThrowIfNotFinite(direction, nameof(direction));
        NumberCheck.ThrowIfNotFinite(detail, nameof(detail));
        NumberCheck.ThrowIfNotAboveZero(size, nameof(size));
        NumberCheck.ThrowIfBelowZero(Depth, nameof(Depth));
        NumberCheck.ThrowIfNotPart(Flattens, nameof(Flattens));
    }

    /// <summary>Gives how far a place is from the outline. It is below 0 inside.</summary>
    internal float FindDistance(Vector2 place)
    {
        return shape == GroundShape.Foot ? FindDistanceFromFoot(place - from) : Vector2.Distance(place, FindNearest(place)) - size;
    }

    /// <summary>Gives how deep a place inside is pressed, as a part of the <see cref="Depth"/>.</summary>
    internal float FindShareOfDepth(Vector2 place)
    {
        if (shape == GroundShape.Foot)
        {
            // The heel and the ball of the foot carry the weight, and the middle hardly any.
            float along = Vector2.Dot(place - from, FindToes()) / size;
            return 0.72f + (0.28f * MathF.Min(MathF.Abs(along + 0.06f) * 5f, 1f));
        }

        Vector2 aside = place - FindNearest(place);
        float part = MathF.Min(aside.Length() / size, 1f);

        if (shape == GroundShape.Round)
        {
            return MathF.Sqrt(1f - (0.9f * part * part));
        }

        // The bars of the tread point forward in the middle.
        float bars = (detail + Vector2.Dot(place - from, direction) + (aside.Length() * 0.8f)) / (size * 1.1f);
        float inBar = MathF.Abs((bars - MathF.Floor(bars)) - 0.5f) * 2f;
        return 0.72f + (0.28f * SteadyNoise.Soften(Math.Clamp((inBar - 0.2f) / 0.5f, 0f, 1f)));
    }

    /// <summary>Gives where the grass at a place falls to, with a length of 1.</summary>
    internal Vector2 FindFall(Vector2 place)
    {
        Vector2 aside = place - (shape == GroundShape.Foot ? from : FindNearest(place));
        float distance = aside.Length();
        Vector2 outward = distance > 0f ? aside / distance : Vector2.UnitX;

        if (direction == Vector2.Zero)
        {
            return outward;
        }

        // What goes over the grass takes it along, and presses it a little to the side near its edge.
        return Vector2.Normalize(direction + (outward * (0.6f * MathF.Min(distance / size, 1f))) + (direction * 0.0001f));
    }

    private Vector2 FindToes()
    {
        return direction == Vector2.Zero ? Vector2.UnitY : direction;
    }

    private Vector2 FindNearest(Vector2 place)
    {
        Vector2 way = to - from;
        float squared = way.LengthSquared();
        float share = squared > 0f ? Math.Clamp(Vector2.Dot(place - from, way) / squared, 0f, 1f) : 0f;
        return from + (way * share);
    }

    /// <summary>A sole, a heel and the narrow part between them.</summary>
    private float FindDistanceFromFoot(Vector2 away)
    {
        Vector2 toes = FindToes();
        Vector2 onFoot = new Vector2(Vector2.Dot(away, toes), Vector2.Dot(away, new Vector2(-toes.Y, toes.X)) * detail) / size;
        float sole = FindDistanceFromOval(onFoot - new Vector2(0.18f, -0.015f), new Vector2(0.32f, WidthOfFoot * 0.5f));
        float heel = FindDistanceFromOval(onFoot - new Vector2(-0.34f, 0f), new Vector2(0.16f, WidthOfFoot * 0.38f));
        float middle = FindDistanceFromOval(onFoot - new Vector2(-0.12f, 0.03f), new Vector2(0.26f, WidthOfFoot * 0.27f));
        return MathF.Min(sole, MathF.Min(heel, middle)) * size;
    }

    private static float FindDistanceFromOval(Vector2 place, Vector2 halfSize)
    {
        return ((place / halfSize).Length() - 1f) * MathF.Min(halfSize.X, halfSize.Y);
    }
}

/// <summary>What a <see cref="GroundPress"/> looks like from above.</summary>
internal enum GroundShape
{
    None,
    Foot,
    Wheel,
    Round,
}
