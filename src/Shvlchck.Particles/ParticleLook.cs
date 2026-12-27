// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Particles;

/// <summary>What particles look like and how they move, for data files. Lengths are in units of the world.</summary>
/// <remarks><see cref="ParticleBurst"/> and <see cref="ParticleStream"/> say how many there are.</remarks>
public abstract record ParticleLook
{
    /// <summary>The slowest and shortest ones have this part of the full values when a file does not say it.</summary>
    internal const float UsualLeastShare = 0.4f;

    /// <summary>Gets the color.</summary>
    [DataValue("The color. An alpha below ff makes it see-through from the start, such as #ffffff80.")]
    public required Color Color { get; init; }

    /// <summary>Gets the color of about every second one, or null.</summary>
    [DataValue("A second color that about half of them have. Leave it out for one color.")]
    public Color? OtherColor { get; init; }

    /// <summary>Gets the color to which all of them change, or null.</summary>
    [DataValue("The color to which they change until the end. Leave it out when they keep their color.")]
    public Color? EndColor { get; init; }

    /// <summary>Gets the part of the picture file, or null for the whole file.</summary>
    [DataValue("Where the little picture is in the picture file. Leave it out for the whole file.")]
    public PicturePart? Part { get; init; }

    /// <summary>Gets how wide and high each one is at first.</summary>
    [DataValue("How wide and high each one is at first.", Minimum = 0, Maximum = 1000)]
    public required float Size { get; init; }

    /// <summary>Gets how wide and high each one is at the end, or null.</summary>
    [DataValue("How wide and high each one is at the end. Leave it out when they keep their size.", Minimum = 0, Maximum = 1000)]
    public float? EndSize { get; init; }

    /// <summary>Gets the longest that one is there, in seconds.</summary>
    [DataValue("The longest that one is there, in seconds.", Minimum = 0.05, Maximum = 60)]
    public required float Seconds { get; init; }

    /// <summary>Gets how far from the place they begin.</summary>
    [DataValue("How far from the place they begin, to each side.", Minimum = 0, Maximum = 1000)]
    public required float Spread { get; init; }

    /// <summary>Gets the fastest that they fly apart along the ground.</summary>
    [DataValue("The fastest that they fly apart along the ground, in units each second.", Minimum = 0, Maximum = 1000)]
    public required float Speed { get; init; }

    /// <summary>Gets the fastest that they fly up.</summary>
    [DataValue("The fastest that they fly up, in units each second.", Minimum = 0, Maximum = 1000)]
    public required float UpwardSpeed { get; init; }

    /// <summary>Gets how much faster they fall each second.</summary>
    [DataValue("How strongly they are pulled down: how much faster they fall each second.", Minimum = 0, Maximum = 1000)]
    public required float Gravity { get; init; }

    /// <summary>Gets the part of the full time and speeds that the shortest and slowest ones have, or null for 0.4.</summary>
    [DataValue(
        "The shortest and slowest ones have this part of 'seconds', 'speed' and 'upwardSpeed'. 1 makes all alike. Without it, it is 0.4.",
        Minimum = 0.05,
        Maximum = 1)]
    public float? LeastShare { get; init; }

    /// <summary>Gets which part of their speed they lose each second, or null for none.</summary>
    [DataValue("Which part of their speed they lose each second, such as 2 for smoke. Leave it out for none.", Minimum = 0, Maximum = 100)]
    public float? Slowing { get; init; }

    /// <summary>Gets how fast all of them rise all the time, or null when they do not.</summary>
    [DataValue("How fast they rise all the time, such as warm smoke, in units each second. Below 0 they sink.", Minimum = -1000, Maximum = 1000)]
    public float? Rising { get; init; }

    /// <summary>Gets how far their way bends to one side or the other each second at most, in degrees, or null for straight ways.</summary>
    [DataValue("How far their way bends to one side or the other each second at most, in degrees, such as for fireflies.", Minimum = 0, Maximum = 3600)]
    public float? BendDegrees { get; init; }

    /// <summary>Gets how far they turn each second at most, in degrees, or null when they stand straight.</summary>
    [DataValue("How far they turn to one side or the other each second at most, in degrees. Leave it out when they stand straight.", Minimum = 0, Maximum = 3600)]
    public float? TurnDegrees { get; init; }

    /// <summary>Gets how they fade, or null when they do not.</summary>
    [DataValue("How they fade: all the time ('even'), mostly at the end ('late') or mostly at first ('early'). Without it they do not.")]
    public ParticleFade? Fade { get; init; }

    /// <summary>Gets the part of their time in which they appear slowly, or null when they are there at once.</summary>
    [DataValue("The part of their time in which they appear slowly. Leave it out when they are there at once.", Minimum = 0, Maximum = 1)]
    public float? AppearShare { get; init; }

    /// <summary>Gets how much of their brightness they keep in the dark, or null for none.</summary>
    [DataValue("How much of their brightness they keep in the dark. 1 is as bright as by day. Without it they are as dark as the world.", Minimum = 0, Maximum = 1)]
    public float? Shine { get; init; }

    /// <summary>Gets how strong the soft light around each one is, or null for none.</summary>
    [DataValue("How strong the soft light around each one is, in a game with effects of light.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }
}

/// <summary>Particles that begin all at once, for data files, such as the dust of a jump.</summary>
public sealed record ParticleBurst : ParticleLook
{
    /// <summary>Gets how many there are.</summary>
    [DataValue("How many there are.", Minimum = 0, Maximum = 1000)]
    public required int Count { get; init; }
}

/// <summary>Particles that begin one after the other for as long as something goes on, for data files, such as smoke.</summary>
public sealed record ParticleStream : ParticleLook
{
    /// <summary>Gets how many begin in one second.</summary>
    [DataValue("How many begin in one second.", Minimum = 0, Maximum = 10000)]
    public required float PerSecond { get; init; }
}
