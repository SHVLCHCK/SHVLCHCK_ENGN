// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// Another way to show a sprite or a mesh: partly gone, as a hologram, as a broken signal, only in the light of a lamp, only where a scanner
/// passes, or as a shimmer.
/// </summary>
/// <remarks>
/// Draw it with <see cref="Frame.Draw(in Guise, in Sprite)"/> or <see cref="Frame.Draw(in Guise, in MeshInstance)"/> in place of the thing
/// itself. The thing keeps its own light, shadow and haze. All sprites or meshes of one figure get the same guise with the same
/// <see cref="Center"/>.
/// </remarks>
/// <param name="Form">What happens to the thing.</param>
public readonly record struct Guise(GuiseForm Form)
{
    /// <summary>Gets how much of the guise is seen, from 0 for the thing as it is to 1. A <see cref="GuiseForm.Dissolved"/> thing does not use it.</summary>
    public float Strength { get; init; } = 1f;

    /// <summary>
    /// Gets how much of a dissolved thing is there, from 0 for nothing to 1 for all of it. For a <see cref="GuiseForm.Scanned"/> one, it is how
    /// far the scanner has come.
    /// </summary>
    public float Share { get; init; } = 1f;

    /// <summary>Gets which places go first, or where a scanner begins.</summary>
    public GuiseWay Way { get; init; }

    /// <summary>Gets the pattern in which a thing dissolves. The places where it is weak go first.</summary>
    /// <remarks><see cref="MixedPattern.Repeat"/> is how often it comes in one unit of the world.</remarks>
    public MixedPattern Pattern { get; init; } = new(PatternForm.Clouds);

    /// <summary>Gets how much the pattern changes the border when a thing goes from a side or a point, from 0 for a smooth border to 1.</summary>
    public float Roughness { get; init; } = 0.3f;

    /// <summary>Gets the side that goes first, seen from the center, for <see cref="GuiseWay.FromSide"/>. The length makes no difference.</summary>
    public Vector3 Side { get; init; } = Vector3.UnitY;

    /// <summary>Gets the place that goes first, for <see cref="GuiseWay.FromPoint"/>, or null for the center.</summary>
    public Vector3? Point { get; init; }

    /// <summary>Gets the middle of the whole figure, or null for that of the sprite or mesh.</summary>
    public Vector3? Center { get; init; }

    /// <summary>Gets how far it is from the middle of the figure to its top, in units of the world.</summary>
    public float Reach { get; init; } = 0.75f;

    /// <summary>Gets how wide the glowing border is, as a part of the way over the whole figure.</summary>
    public float EdgeWidth { get; init; } = 0.12f;

    /// <summary>Gets the color of the border, or of the light that a hologram is made of.</summary>
    public Color Color { get; init; } = new(1f, 0.45f, 0.1f);

    /// <summary>Gets the color where the border is brightest.</summary>
    public Color HotColor { get; init; } = new(1f, 0.95f, 0.7f);

    /// <summary>Gets how much the border gives light by itself, from 0 for the light of the world to 1.</summary>
    public float Heat { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around the border is, from 0 for none to 1. It needs <see cref="Frame.UseEffects"/>.</summary>
    public float Halo { get; init; }

    /// <summary>Gets how dark the thing gets before it goes, from 0 to 1 for black as coal.</summary>
    public float Char { get; init; }

    /// <summary>Gets the lamp in whose light the thing is seen, for <see cref="GuiseForm.InLight"/>. It lights nothing. Draw it too for that.</summary>
    public Lamp? Lamp { get; init; }

    /// <summary>Gets how much time went by, in seconds. What moves in a guise moves with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1 that makes this one look different from others.</summary>
    public float Chance { get; init; }

    /// <summary>Gets how it is drawn. The outline makes no difference. On a pixelated texture, it has the pixels of that one.</summary>
    public PaintingLook Look { get; init; }

    internal bool IsShimmer => Form == GuiseForm.Shimmer;

    internal void ThrowIfImpossible()
    {
        ThrowIfUnknown(Form, nameof(Form));
        ThrowIfUnknown(Way, nameof(Way));
        Pattern.ThrowIfImpossible();
        Look.ThrowIfImpossible();
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Share, nameof(Share));
        NumberCheck.ThrowIfNotPart(Roughness, nameof(Roughness));
        NumberCheck.ThrowIfNotDirection(Side, nameof(Side));
        NumberCheck.ThrowIfNotFinite(Point ?? Vector3.Zero, nameof(Point));
        NumberCheck.ThrowIfNotFinite(Center ?? Vector3.Zero, nameof(Center));
        NumberCheck.ThrowIfNotAboveZero(Reach, nameof(Reach));
        NumberCheck.ThrowIfNotPart(EdgeWidth, nameof(EdgeWidth));
        NumberCheck.ThrowIfNotPart(Heat, nameof(Heat));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        NumberCheck.ThrowIfNotPart(Char, nameof(Char));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotFinite(Chance, nameof(Chance));
        Lamp?.ThrowIfImpossible();

        if (Form == GuiseForm.InLight && Lamp is null)
        {
            throw new ArgumentException("A thing that is seen only in the light of a lamp needs one. Set Lamp to the lamp.", nameof(Lamp));
        }
    }

    private static void ThrowIfUnknown<T>(T value, string name)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentException($"{name} is {value}, but it must be one of the names of {typeof(T).Name}.", name);
        }
    }
}

/// <summary>What a <see cref="Guise"/> does to a thing.</summary>
public enum GuiseForm
{
    /// <summary>A part of it is gone, with a glowing border. <see cref="Guise.Share"/> says how much is still there.</summary>
    Dissolved = 0,

    /// <summary>It is made of light in one color, with lines that move up.</summary>
    Hologram = 1,

    /// <summary>Its rows slip to the sides, its colors come apart, and pieces of it are missing for a moment.</summary>
    BrokenSignal = 2,

    /// <summary>It is seen only where <see cref="Guise.Lamp"/> shines.</summary>
    InLight = 3,

    /// <summary>It is seen only for a short time, where a line of light passes. <see cref="Guise.Share"/> says how far the line has come.</summary>
    Scanned = 4,

    /// <summary>It cannot be seen, but it bends the picture behind it a little.</summary>
    Shimmer = 5,
}

/// <summary>Which places of a thing go first.</summary>
public enum GuiseWay
{
    /// <summary>Those where the pattern is weak.</summary>
    ByPattern = 0,

    /// <summary>Those on the side of <see cref="Guise.Side"/>.</summary>
    FromSide = 1,

    /// <summary>Those near <see cref="Guise.Point"/>.</summary>
    FromPoint = 2,
}
