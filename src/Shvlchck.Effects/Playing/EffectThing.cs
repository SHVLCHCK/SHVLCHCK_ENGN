// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Particles;

namespace Shvlchck.Effects;

/// <summary>One thing of an effect that flies: a particle, a puff or a piece.</summary>
internal struct EffectThing
{
    public Particle Particle;

    /// <summary>How it was when the style last drew a new picture.</summary>
    public Particle Shown;

    /// <summary>The place of its effect in the player.</summary>
    public int Slot;

    public ReadyFlying Part;

    public float Size;

    public float Opacity;

    public Color Color;

    /// <summary>A number from 0 to 1 that makes it look different from others.</summary>
    public float Chance;

    /// <summary>Whether it began where something burst, and so does not move along with its effect.</summary>
    public bool IsLoose;

    /// <summary>The place of the band behind it in <see cref="RibbonTrails"/>, or -1.</summary>
    public int Trail;

    public readonly bool MovesAlong => Part.MovesAlong && !IsLoose;
}
