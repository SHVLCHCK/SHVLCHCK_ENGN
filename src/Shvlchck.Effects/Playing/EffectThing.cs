// 261229_code
// 261229_documentation
using System.Numerics;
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

    /// <summary>Where it began. Only a piece of the figure needs it.</summary>
    public Vector3 Start;

    /// <summary>Which of the pieces of its figure it is, or -1 for everything else.</summary>
    public int OwnPiece;

    /// <summary>To which break of the figure the piece belongs.</summary>
    public int BreakNumber;

    /// <summary>Where it was when it set out to where its effect ends.</summary>
    public Vector3 SetOutFrom;

    /// <summary>Whether it has set out, and so no longer flies its own way.</summary>
    public bool HasSetOut;

    public readonly bool MovesAlong => Part.MovesAlong && !IsLoose;
}
