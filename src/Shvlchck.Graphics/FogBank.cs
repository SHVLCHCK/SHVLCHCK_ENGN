// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Fog in a flat view, such as over the ground of a level. Draw several of them behind each other with <see cref="Frame.Draw(in FogBank)"/>.</summary>
/// <remarks>It covers what is behind it. <see cref="FlatWeather"/> moves such banks with the wind and the camera.</remarks>
/// <param name="Area">Where it is, in units of the world: left, bottom, right and top.</param>
/// <param name="Color">Its color.</param>
public readonly record struct FogBank(Vector4 Area, Color Color)
{
    /// <summary>Gets how much it hides where it is thickest, from 0 to 1.</summary>
    public float Amount { get; init; } = 0.6f;

    /// <summary>Gets how large its lumps are, in units of the world.</summary>
    public float LumpSize { get; init; } = 3f;

    /// <summary>Gets how much the fog has holes and lumps, from 0 for an even veil to 1.</summary>
    public float Lumps { get; init; } = 0.8f;

    /// <summary>Gets which part of its height it needs to end softly at the top, from 0 for none to 1 for all of it.</summary>
    public float SoftTop { get; init; } = 0.8f;

    /// <summary>Gets how far the wind has carried it, in units of the world.</summary>
    public Vector2 Carried { get; init; }

    /// <summary>Gets how much time went by, in seconds. The lumps change with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1 that makes this one look different from others.</summary>
    public float Chance { get; init; }

    /// <summary>Gets how it is drawn. The outline makes no difference.</summary>
    public PaintingLook Look { get; init; }

    /// <summary>Gets how near it is, as the Z of a <see cref="Sprite"/>.</summary>
    public float Depth { get; init; }

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(new Vector3(Area.X, Area.Y, Area.Z), nameof(Area));
        NumberCheck.ThrowIfNotFinite(Area.W, nameof(Area));
        NumberCheck.ThrowIfNotPart(Amount, nameof(Amount));
        NumberCheck.ThrowIfNotAboveZero(LumpSize, nameof(LumpSize));
        NumberCheck.ThrowIfNotPart(Lumps, nameof(Lumps));
        NumberCheck.ThrowIfNotPart(SoftTop, nameof(SoftTop));
        NumberCheck.ThrowIfNotFinite(Carried, nameof(Carried));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotFinite(Chance, nameof(Chance));
        NumberCheck.ThrowIfNotFinite(Depth, nameof(Depth));
        Look.ThrowIfImpossible();
    }
}
