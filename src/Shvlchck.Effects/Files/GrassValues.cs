// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of grass in the file of an effect. <see cref="EffectGrass"/> uses them.</summary>
public sealed record GrassValues
{
    /// <summary>Gets the name of the color at the ground.</summary>
    [DataValue("The name of the color of the blades at the ground, where little light arrives.")]
    public required string RootColor { get; init; }

    /// <summary>Gets the name of the color at the tips.</summary>
    [DataValue("The name of the color of the blades at their tips.")]
    public required string TipColor { get; init; }

    /// <summary>Gets the name of the color of dry blades.</summary>
    [DataValue("The name of the color of dry blades at their tips. It is needed with 'dryness'.")]
    public string? DryColor { get; init; }

    /// <summary>Gets how many blades are dry, or null for none.</summary>
    [DataValue("How many of the blades are dry. 1 is all of them. Without it, none are.", Minimum = 0, Maximum = 1)]
    public float? Dryness { get; init; }

    /// <summary>Gets how much grass there is, or null for all of it.</summary>
    [DataValue("How much of the grass there is. 0 is none, and 1 every blade that the game planted, which also counts without this value.", Minimum = 0, Maximum = 1)]
    public float? Amount { get; init; }

    /// <summary>Gets how long the longest blades are.</summary>
    [DataValue("How long the longest blades are, in units.", Minimum = 0.001, Maximum = 100)]
    public required float Height { get; init; }

    /// <summary>Gets how much shorter others are, or null for 0.5.</summary>
    [DataValue("How much shorter others are. 0 is all the same, and 1 has some that hardly come out of the ground. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? HeightDifference { get; init; }

    /// <summary>Gets how wide a blade is at the ground.</summary>
    [DataValue("How wide a blade is at the ground, in units. A tenth or a twentieth of 'height' looks right.", Minimum = 0.0001, Maximum = 10)]
    public required float Width { get; init; }

    /// <summary>Gets how far the wind bends it, or null for 0.7.</summary>
    [DataValue("How far the wind bends it. 0 is stiff and 1 is soft. Without it, this is 0.7.", Minimum = 0, Maximum = 1)]
    public float? Softness { get; init; }

    /// <summary>Gets how far blades lean without wind, or null for 0.4.</summary>
    [DataValue("How far the blades lean to all sides without wind. 0 is upright, and 1 hangs down. Without it, this is 0.4.", Minimum = 0, Maximum = 1)]
    public float? Lean { get; init; }

    /// <summary>Gets how much brighter blades get in the wind, or null for 0.5.</summary>
    [DataValue("How much brighter the blades get when the wind bends them. It shows gusts from far away. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Shine { get; init; }

    /// <summary>Gets up to where all blades are drawn, or null for 10.</summary>
    [DataValue("Up to which distance from the viewer all blades are drawn, in units. Farther away, there are fewer and wider ones. It decides most about how much time the grass costs. Without it, this is 10.", Minimum = 0.1, Maximum = 1000)]
    public float? FullDistance { get; init; }

    /// <summary>Gets where the last blades end, or null for 90.</summary>
    [DataValue("How far from the viewer the last blades sink into the ground, in units. Beyond it, only the ground is seen, so give it the color of the grass. Without it, this is 90.", Minimum = 0.1, Maximum = 10000)]
    public float? Reach { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        yield return ("rootColor", RootColor);
        yield return ("tipColor", TipColor);
        yield return ("dryColor", DryColor);
    }
}
