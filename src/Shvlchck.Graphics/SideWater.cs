// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// Water in a flat view: seen from the side, such as a pond or a stream, or from slightly above. It mirrors what is above it, bends and colors what
/// is in it, and covers the whole picture when the camera is below its surface. Draw it with <see cref="Frame.Draw(in SideWater)"/>.
/// </summary>
/// <remarks>
/// It changes everything on its draw layer and on those below, so draw what stands in front of it on a layer above. It needs a flat camera, so call
/// <see cref="Frame.UseCamera"/> before.
/// </remarks>
/// <param name="Line">The surface, with its waves and splashes.</param>
/// <param name="Look">What the water looks like.</param>
public readonly record struct SideWater(WaterLine Line, SideWaterLook Look)
{
    /// <summary>Gets how far down the water goes, in units of the world.</summary>
    public float Bottom { get; init; } = -1000f;

    /// <summary>Gets the draw layer. It is drawn after everything else on its layer.</summary>
    public int Layer { get; init; }

    internal void ThrowIfImpossible()
    {
        if (Line is null || Look is null)
        {
            throw new ArgumentException("The water has no line or no look. Create it with new SideWater(line, look).", nameof(Line));
        }

        NumberCheck.ThrowIfNotFinite(Bottom, nameof(Bottom));
        Look.ThrowIfImpossible();
    }
}

/// <summary>What a <see cref="SideWater"/> looks like. The usual values are a clear pond.</summary>
public sealed record SideWaterLook
{
    /// <summary>Gets the color of deep water.</summary>
    public Color DeepColor { get; init; } = new(0.07f, 0.27f, 0.36f);

    /// <summary>Gets the color of the thin line at the surface, and of the light that comes from above.</summary>
    public Color LineColor { get; init; } = new(0.72f, 0.92f, 0.96f);

    /// <summary>Gets the color of foam.</summary>
    public Color FoamColor { get; init; } = new(0.94f, 0.98f, 1f);

    /// <summary>Gets how deep one sees until half of the colors are gone, in units of the world.</summary>
    public float ClearDistance { get; init; } = 2.5f;

    /// <summary>Gets how much of the color of the water is there right below its surface, from 0 to 1.</summary>
    public float Tint { get; init; } = 0.3f;

    /// <summary>Gets how wide the line at the surface is, in units of the world. 0 is none.</summary>
    public float LineWidth { get; init; } = 0.06f;

    /// <summary>Gets how much of the world above the water mirrors, from 0 to 1.</summary>
    public float Mirror { get; init; } = 0.55f;

    /// <summary>Gets how far down the mirror picture goes until it is gone, in units of the world. Below <see cref="SurfaceDepth"/>, it only begins to go.</summary>
    public float MirrorReach { get; init; } = 2f;

    /// <summary>
    /// Gets how high the part of the picture is that shows the surface from above, in units of the world. 0 is a view straight from the side. With
    /// more, one looks down on the water a little, and only below that part begins what is under it.
    /// </summary>
    public float SurfaceDepth { get; init; }

    /// <summary>Gets how much ripples bend the mirror picture, from 0 to 1.</summary>
    public float RippleStrength { get; init; } = 0.25f;

    /// <summary>Gets how large ripples are, in units of the world.</summary>
    public float RippleSize { get; init; } = 0.8f;

    /// <summary>Gets how fast ripples change. 1 is a light wind.</summary>
    public float RippleSpeed { get; init; } = 1f;

    /// <summary>Gets how fast the water flows to the right, in units of the world in one second. Below 0, it flows to the left.</summary>
    public float FlowSpeed { get; init; }

    /// <summary>Gets how much everything in the water bends slowly, from 0 to 1.</summary>
    public float Bending { get; init; } = 0.3f;

    /// <summary>Gets how strong the beams of light from above are, from 0 to 1.</summary>
    public float Beams { get; init; }

    /// <summary>Gets how strong the moving net of light in the water is, from 0 to 1.</summary>
    public float LightPatterns { get; init; }

    /// <summary>Gets how much foam a splash and a fast stream make, from 0 to 1.</summary>
    public float Foam { get; init; } = 0.6f;

    /// <summary>Gets how it is drawn: smoothly, with hard edges and few colors, or in the pixels of the art. The outline makes no difference.</summary>
    public PaintingLook Look { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotAboveZero(ClearDistance, nameof(ClearDistance));
        NumberCheck.ThrowIfNotPart(Tint, nameof(Tint));
        NumberCheck.ThrowIfBelowZero(LineWidth, nameof(LineWidth));
        NumberCheck.ThrowIfNotPart(Mirror, nameof(Mirror));
        NumberCheck.ThrowIfNotAboveZero(MirrorReach, nameof(MirrorReach));
        NumberCheck.ThrowIfBelowZero(SurfaceDepth, nameof(SurfaceDepth));
        NumberCheck.ThrowIfNotPart(RippleStrength, nameof(RippleStrength));
        NumberCheck.ThrowIfNotAboveZero(RippleSize, nameof(RippleSize));
        NumberCheck.ThrowIfNotFinite(RippleSpeed, nameof(RippleSpeed));
        NumberCheck.ThrowIfNotFinite(FlowSpeed, nameof(FlowSpeed));
        NumberCheck.ThrowIfNotPart(Bending, nameof(Bending));
        NumberCheck.ThrowIfNotPart(Beams, nameof(Beams));
        NumberCheck.ThrowIfNotPart(LightPatterns, nameof(LightPatterns));
        NumberCheck.ThrowIfNotPart(Foam, nameof(Foam));
        Look.ThrowIfImpossible();
    }
}
