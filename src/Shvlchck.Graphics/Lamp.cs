// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A light with a place in the world. Draw it with <see cref="Frame.Draw(in Lamp)"/>.</summary>
/// <remarks>
/// It works in two ways, and the camera decides which one:<br/>
/// With <see cref="CameraView.Flat"/>, it lights the picture around it, on all layers that the effects change. This needs
/// <see cref="Frame.UseEffects"/>, whose <see cref="WorldEffects.LightColor"/> says how dark the world is without lamps. From 1 on, a color
/// cannot get brighter than in its file.<br/>
/// With <see cref="CameraView.Perspective"/>, it lights the sides of the things around it that face it: meshes, and sprites with
/// <see cref="Sprite.IsLit"/>. This needs <see cref="Frame.UseLight"/>, whose strengths say how dark the world is without lamps. It can also
/// be a cone that shines in one direction. One picture shows <see cref="MostInSpace"/> of them.<br/>
/// The lights of all lamps are added up with the other light. No wall stops them, and they throw no shadows. The lamp itself cannot be seen,
/// so draw something with a <see cref="Glow"/> or a <see cref="MeshInstance.OwnLight"/> at the same place.
/// </remarks>
/// <param name="Reach">How far the light reaches to each side, in units of the world. It fades softly and ends there.</param>
public readonly record struct Lamp(float Reach)
{
    /// <summary>The most lamps that one picture with a perspective camera shows. All of them can light the same thing.</summary>
    /// <remarks>
    /// When a game draws more, the ones that matter least for the picture go out softly before others take their places, so that nothing
    /// jumps. Lamps whose light cannot be seen from the camera take no place.
    /// </remarks>
    public const int MostInSpace = 32;

    /// <summary>The widest cone, in degrees. It lights half of everything around it.</summary>
    internal const float WidestCone = 180f;

    private const float UsualConeDegrees = 60f;
    private const float UsualConeSoftness = 0.5f;

    /// <summary>Gets the middle of the light. Z makes no difference with a flat camera, because the light reaches everything there.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets the color. Its alpha makes no difference.</summary>
    public Color Color { get; init; } = Color.White;

    /// <summary>Gets how much light there is in the middle. 1 is full light.</summary>
    /// <remarks>
    /// With a perspective camera, the light gets weaker as fast as real light does: half of the way to its end, less than a fifth is left.
    /// So a lamp there needs more, such as 4 for a street lamp.
    /// </remarks>
    public float Strength { get; init; } = 1f;

    /// <summary>Gets how high the light is for its width. 1 is a circle, and 0.7 looks right on ground that is seen at a slant.</summary>
    /// <remarks>It counts only with a flat camera.</remarks>
    public float HeightForWidth { get; init; } = 1f;

    /// <summary>Gets the way that a cone of light shines, or 0 for a lamp that shines to all sides. The length makes no difference.</summary>
    /// <remarks>A cone needs a perspective camera.</remarks>
    public Vector3 Direction { get; init; }

    /// <summary>Gets how wide a cone is from one side to the other, in degrees, above 0 and at most 180.</summary>
    public float ConeDegrees { get; init; } = UsualConeDegrees;

    /// <summary>Gets which part of a cone gets softly darker, from 0 for a sharp edge to 1 for a light that fades from the middle on.</summary>
    public float ConeSoftness { get; init; } = UsualConeSoftness;

    /// <summary>Whether it shines only in one direction.</summary>
    internal bool IsCone => Direction != Vector3.Zero;

    /// <summary>Stops a lamp that was never set, and numbers that would make its light vanish.</summary>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotAboveZero(Reach, nameof(Reach));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfBelowZero(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotAboveZero(HeightForWidth, nameof(HeightForWidth));

        if (IsCone)
        {
            NumberCheck.ThrowIfNotDirection(Direction, nameof(Direction));
            NumberCheck.ThrowIfNotAboveZero(ConeDegrees, nameof(ConeDegrees));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(ConeDegrees, WidestCone, nameof(ConeDegrees));
            NumberCheck.ThrowIfNotPart(ConeSoftness, nameof(ConeSoftness));
        }
    }
}
