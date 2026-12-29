// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>A pattern that the graphics library paints by a formula. All of them can be mixed with each other.</summary>
/// <remarks>Each has the number that it has in the graphics library, so a new one is added at the end of both lists.</remarks>
[JsonConverter(typeof(DataEnumConverter<EffectPattern>))]
public enum EffectPattern
{
    /// <summary>Soft lumps, such as mist or smoke.</summary>
    Clouds = 1,

    /// <summary>Tongues of fire that rise.</summary>
    Flames = 2,

    /// <summary>Bright lines that swing and cross, like light on the ground of a pool.</summary>
    Waves = 3,

    /// <summary>Mist that is drawn around the middle.</summary>
    Swirl = 4,

    /// <summary>Thin branches of electricity that never stand still.</summary>
    Sparks = 5,

    /// <summary>Feathers of ice, as on a cold window.</summary>
    Frost = 6,

    /// <summary>Ragged cracks between uneven pieces.</summary>
    Cracks = 7,

    /// <summary>Flat pieces that each catch the light in their own way, like cut glass.</summary>
    Crystals = 8,

    /// <summary>Fields with six sides.</summary>
    Honeycomb = 9,

    /// <summary>Round scales that cover each other in rows.</summary>
    Scales = 10,

    /// <summary>Straight lines that cross.</summary>
    Net = 11,

    /// <summary>Round bubbles of different sizes.</summary>
    Bubbles = 12,

    /// <summary>Small stars that twinkle.</summary>
    Stars = 13,

    /// <summary>Plus signs of different sizes.</summary>
    Crosses = 14,

    /// <summary>Arrows that point up.</summary>
    Arrows = 15,

    /// <summary>Rows of signs that belong to no real writing.</summary>
    Runes = 16,

    /// <summary>The same signs around the middle, between two thin circles.</summary>
    RuneRing = 17,

    /// <summary>A star of long straight lines between two circles.</summary>
    Seal = 18,

    /// <summary>Rings that lie in each other.</summary>
    Rings = 19,

    /// <summary>Rays that run outward from the middle.</summary>
    Rays = 20,

    /// <summary>Arms that wind around the middle.</summary>
    Spiral = 21,

    /// <summary>Threads that wind along each other.</summary>
    Strands = 22,

    /// <summary>Bright lumps that follow each other, such as strength that flows through a beam.</summary>
    Pulses = 23,

    /// <summary>Thick drops that run down.</summary>
    Drips = 24,

    /// <summary>A bright slanted band, such as the shine that runs over a card.</summary>
    Gleam = 25,

    /// <summary>Long strands that hang down, such as falling water. Let it flow down for a waterfall.</summary>
    Falls = 26,
}

/// <summary>How two patterns come together.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectPatternMix>))]
public enum EffectPatternMix
{
    /// <summary>Only where both are.</summary>
    Both = 0,

    /// <summary>Wherever one of them is.</summary>
    Either = 1,

    /// <summary>The first one, except where the second one is.</summary>
    Without = 2,

    /// <summary>The second one is not seen, but it bends the first one.</summary>
    Bends = 3,
}

/// <summary>Where a pattern is seen.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectPatternMask>))]
public enum EffectPatternMask
{
    /// <summary>In a circle with a soft edge. On a ball, it is all of it.</summary>
    Disk = 0,

    /// <summary>Everywhere.</summary>
    Whole = 1,

    /// <summary>In a ring. On a ball, it is a belt around its middle.</summary>
    Ring = 2,

    /// <summary>Mostly at the edge, as on a bubble.</summary>
    Edge = 3,

    /// <summary>Solid at the bottom, and gone at the top.</summary>
    FadesUp = 4,

    /// <summary>In the shape of a pointed crystal.</summary>
    Crystal = 5,

    /// <summary>In a ragged gap that is pointed at both ends, as if something was torn.</summary>
    Gap = 6,
}

/// <summary>In which order the places of a pattern appear while it grows.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectPatternGrowth>))]
public enum EffectPatternGrowth
{
    /// <summary>In uneven spots, as if it burned away or froze over.</summary>
    Spots = 0,

    /// <summary>From the middle to the edge. On a ball, it is from the top to the bottom.</summary>
    Outward = 1,

    /// <summary>From the bottom to the top.</summary>
    Upward = 2,

    /// <summary>One piece after the other, such as the fields of a honeycomb.</summary>
    Pieces = 3,

    /// <summary>Around the middle, as if somebody drew it.</summary>
    Around = 4,
}
