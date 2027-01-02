// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// What a <see cref="Relief"/> is made of and what form it has. It can be a part of a data file. All lengths are in the units of <see cref="Relief.Scale"/>.
/// </summary>
public sealed record ReliefLook
{
    private const float LongestLength = 1000f;

    /// <summary>Gets its form.</summary>
    [DataValue("Its form.")]
    public required ReliefShape Shape { get; init; }

    /// <summary>Gets what it is made of.</summary>
    [DataValue("What it is made of.")]
    public required ReliefMaterial Material { get; init; }

    /// <summary>Gets what is cut into it.</summary>
    [DataValue("What is cut into it. Left out, it is plain.")]
    public ReliefPattern? Pattern { get; init; }

    /// <summary>Gets how large the round or cut corners are.</summary>
    [DataValue("How large the round or cut corners are. 0 leaves them sharp. Left out, it is 0.", Minimum = 0, Maximum = LongestLength)]
    public float? Corner { get; init; }

    /// <summary>Gets how wide it is from its outer to its inner edge, or 0 when it has no hole.</summary>
    [DataValue("How wide it is from its outer to its inner edge, for a frame. 0 is for a shape without a hole. Left out, it is 0.", Minimum = 0, Maximum = LongestLength)]
    public float? Border { get; init; }

    /// <summary>Gets how wide the edge is that slopes down.</summary>
    [DataValue("How wide the edge is that slopes down. 0 makes it flat. Left out, it is 0.", Minimum = 0, Maximum = LongestLength)]
    public float? Bevel { get; init; }

    /// <summary>Gets how steep that edge is. 1 is about 45 degrees.</summary>
    [DataValue("How steep that edge is. 1 is about 45 degrees. Left out, it is 1.", Minimum = 0, Maximum = 4)]
    public float? Depth { get; init; }

    /// <summary>Gets how large one piece of the pattern is.</summary>
    [DataValue("How large one piece of the pattern is. Left out, it is 10.", Minimum = 0.001, Maximum = LongestLength)]
    public float? PatternSize { get; init; }

    /// <summary>Gets how deep the pattern is cut, and how much one sees of its color.</summary>
    [DataValue("How deep the pattern is cut, and how much one sees of its color. Left out, it is 0.5.", Minimum = 0, Maximum = 1)]
    public float? PatternStrength { get; init; }

    /// <summary>Gets how much the pattern glows in the glow color.</summary>
    [DataValue("How much the pattern glows in the color of the glow, such as fire in the cracks of a stone. Left out, it is 0.", Minimum = 0, Maximum = 2)]
    public float? PatternGlow { get; init; }

    /// <summary>Gets how brightly it mirrors light, from 0 for dull to 1 for polished.</summary>
    [DataValue("How brightly it mirrors light, from 0 for dull to 1 for polished. Left out, it is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Gloss { get; init; }

    /// <summary>Gets how much it shimmers in all colors, like foil.</summary>
    [DataValue("How much it shimmers in all colors when it is tilted, like foil. Left out, it does not.", Minimum = 0, Maximum = 1)]
    public float? Foil { get; init; }

    /// <summary>Gets how far a light or a shadow goes on beyond the shape.</summary>
    [DataValue("How far it goes on beyond its shape and gets softer. It is only for the materials light and shadow. Left out, it is 0.", Minimum = 0, Maximum = LongestLength)]
    public float? Reach { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfOutside(Corner ?? 0f, 0f, LongestLength, nameof(Corner));
        NumberCheck.ThrowIfOutside(Border ?? 0f, 0f, LongestLength, nameof(Border));
        NumberCheck.ThrowIfOutside(Bevel ?? 0f, 0f, LongestLength, nameof(Bevel));
        NumberCheck.ThrowIfOutside(Depth ?? 1f, 0f, 4f, nameof(Depth));
        NumberCheck.ThrowIfOutside(PatternSize ?? 10f, 0.001f, LongestLength, nameof(PatternSize));
        NumberCheck.ThrowIfNotPart(PatternStrength ?? 0.5f, nameof(PatternStrength));
        NumberCheck.ThrowIfOutside(PatternGlow ?? 0f, 0f, 2f, nameof(PatternGlow));
        NumberCheck.ThrowIfNotPart(Gloss ?? 0.5f, nameof(Gloss));
        NumberCheck.ThrowIfNotPart(Foil ?? 0f, nameof(Foil));
        NumberCheck.ThrowIfOutside(Reach ?? 0f, 0f, LongestLength, nameof(Reach));
    }
}

/// <summary>The form of a <see cref="Relief"/>. ReliefShapes.hlsli uses the same numbers.</summary>
[JsonConverter(typeof(DataEnumConverter<ReliefShape>))]
public enum ReliefShape
{
    /// <summary>A rectangle. Its corners can be round.</summary>
    Box = 0,

    /// <summary>A rectangle whose corners are cut off.</summary>
    CutBox = 1,

    /// <summary>A circle, or an oval when it is not as wide as high.</summary>
    Oval = 2,

    /// <summary>Six corners, with one at the top.</summary>
    Hexagon = 3,

    /// <summary>A square that stands on a corner.</summary>
    Diamond = 4,

    /// <summary>A shield that is flat at the top and pointed at the bottom.</summary>
    Shield = 5,

    /// <summary>A band with pointed ends, such as for a name.</summary>
    Banner = 6,

    /// <summary>The shape of a sign, which <see cref="Relief.Sign"/> says.</summary>
    Sign = 7,
}

/// <summary>What a <see cref="Relief"/> is made of. Relief.frag.hlsl uses the same numbers.</summary>
[JsonConverter(typeof(DataEnumConverter<ReliefMaterial>))]
public enum ReliefMaterial
{
    /// <summary>Brushed metal that mirrors a bright room.</summary>
    Metal = 0,

    /// <summary>Rough stone.</summary>
    Stone = 1,

    /// <summary>A cut gem with light inside.</summary>
    Gem = 2,

    /// <summary>Old paper, for texts.</summary>
    Paper = 3,

    /// <summary>A smooth pane. The alpha of its color says how much one sees through it.</summary>
    Glass = 4,

    /// <summary>Wood with its grain from top to bottom.</summary>
    Wood = 5,

    /// <summary>A light without a surface, such as around a card that is chosen. Its pattern can only be lines, which makes it a dashed line that runs.</summary>
    Light = 6,

    /// <summary>A soft shadow on what is behind it.</summary>
    Shadow = 7,
}

/// <summary>What is cut into a <see cref="Relief"/>. ReliefPatterns.hlsli uses the same numbers.</summary>
[JsonConverter(typeof(DataEnumConverter<ReliefPattern>))]
public enum ReliefPattern
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>Cracks, as in dry ground.</summary>
    Cracks = 1,

    /// <summary>Scales that overlap, like those of a fish.</summary>
    Scales = 2,

    /// <summary>Waves above each other.</summary>
    Waves = 3,

    /// <summary>Rays from the middle.</summary>
    Rays = 4,

    /// <summary>Cells with six corners.</summary>
    Cells = 5,

    /// <summary>Thin lines along the edge.</summary>
    Lines = 6,

    /// <summary>Winding veins, like roots or smoke.</summary>
    Veins = 7,
}
