// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// Slime in a flat view: drops that flow into each other and apart again, with one edge around all of them. Draw it with
/// <see cref="Frame.Draw(in Slime, ReadOnlySpan{SlimeDrop})"/>.
/// </summary>
/// <remarks>The game says in every picture where the drops are. <c>EffectSlime</c> of Shvlchck.Effects moves them.</remarks>
/// <param name="Color">Its color. Its alpha says how much it hides what is behind it.</param>
public readonly record struct Slime(Color Color)
{
    /// <summary>The most drops that one slime can have.</summary>
    public const int MostDrops = 48;

    /// <summary>Gets the color of its edge.</summary>
    public Color EdgeColor { get; init; } = new(0.05f, 0.2f, 0.06f);

    /// <summary>Gets the color where light hits it, and where it is hot.</summary>
    public Color ShineColor { get; init; } = new(0.92f, 1f, 0.85f);

    /// <summary>Gets how wide its edge is, in units of the world. 0 is none.</summary>
    public float EdgeWidth { get; init; } = 0.06f;

    /// <summary>Gets how strong the light on it is, from 0 for dull to 1 for wet.</summary>
    public float Shine { get; init; } = 0.8f;

    /// <summary>Gets how much of it is hot and gives light by itself, from 0 to 1. Slime of lava has a dark crust with hot places between it.</summary>
    public float Heat { get; init; }

    /// <summary>Gets how bright its own light is. More than 1 counts only in a picture with <see cref="BrightLight"/>.</summary>
    public float Brightness { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around its hot places is, from 0 to 1. It needs <see cref="WorldEffects"/> or <see cref="BrightLight"/>.</summary>
    public float Halo { get; init; }

    /// <summary>Gets how high the ground is on which it lies, or null for none. Nothing of it is seen below.</summary>
    public float? GroundHeight { get; init; }

    /// <summary>Gets how high the ceiling is from which it hangs, or null for none. Nothing of it is seen above.</summary>
    public float? CeilingHeight { get; init; }

    /// <summary>Gets how much time went by, in seconds. Its hot places move with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets how it is drawn. The outline makes no difference, because it has <see cref="EdgeWidth"/>.</summary>
    public PaintingLook Look { get; init; }

    /// <summary>Gets how near it is, as the Z of a <see cref="Sprite"/>.</summary>
    public float Depth { get; init; }

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    internal void ThrowIfImpossible(ReadOnlySpan<SlimeDrop> drops)
    {
        if (drops.Length > MostDrops)
        {
            throw new ArgumentException($"The slime has {drops.Length} drops. It can have {MostDrops}, so draw a second one for the others.", nameof(drops));
        }

        foreach (ref readonly SlimeDrop drop in drops)
        {
            NumberCheck.ThrowIfNotFinite(drop.Place, nameof(drop.Place));
            NumberCheck.ThrowIfBelowZero(drop.Radius, nameof(drop.Radius));
        }

        NumberCheck.ThrowIfBelowZero(EdgeWidth, nameof(EdgeWidth));
        NumberCheck.ThrowIfNotPart(Shine, nameof(Shine));
        NumberCheck.ThrowIfNotPart(Heat, nameof(Heat));
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        NumberCheck.ThrowIfNotFinite(GroundHeight ?? 0f, nameof(GroundHeight));
        NumberCheck.ThrowIfNotFinite(CeilingHeight ?? 0f, nameof(CeilingHeight));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotFinite(Depth, nameof(Depth));
        Look.ThrowIfImpossible();
    }
}

/// <summary>One drop of a <see cref="Slime"/>. Two drops flow together when they are closer than about three times their radius.</summary>
/// <param name="Place">Its middle, in units of the world.</param>
/// <param name="Radius">How large it is when it is alone.</param>
public readonly record struct SlimeDrop(Vector2 Place, float Radius);
