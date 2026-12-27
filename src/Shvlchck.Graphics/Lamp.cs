// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A light with a place in the world, for a picture with <see cref="WorldEffects"/>. Draw it with <see cref="Frame.Draw(in Lamp)"/>.</summary>
/// <remarks>
/// It lights everything around it, on all layers that the effects change, and no wall stops it. The lamp itself cannot be seen, so
/// draw a sprite with a <see cref="Glow"/> at the same place.<br/>
/// The lights of all lamps and of <see cref="WorldEffects.LightColor"/> are added up. From 1 on, a color cannot get brighter than in
/// its file.<br/>
/// It needs a camera with <see cref="CameraView.Flat"/>.
/// </remarks>
/// <param name="Reach">How far the light reaches to each side, in units of the world. It fades evenly and ends there.</param>
public readonly record struct Lamp(float Reach)
{
    /// <summary>Gets the middle of the light. Z makes no difference, because the light reaches everything there.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets the color. Its alpha makes no difference.</summary>
    public Color Color { get; init; } = Color.White;

    /// <summary>Gets how much light there is in the middle. 1 is full light.</summary>
    public float Strength { get; init; } = 1f;

    /// <summary>Gets how high the light is for its width. 1 is a circle, and 0.7 looks right on ground that is seen at a slant.</summary>
    public float HeightForWidth { get; init; } = 1f;

    /// <summary>Stops a lamp that was never set, and numbers that would make its light vanish.</summary>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotAboveZero(Reach, nameof(Reach));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfBelowZero(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotAboveZero(HeightForWidth, nameof(HeightForWidth));
    }
}
