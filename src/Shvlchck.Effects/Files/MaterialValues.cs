// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of a material in the file of an effect. <see cref="EffectSurface"/> uses them.</summary>
public sealed record MaterialValues
{
    /// <summary>Gets the name of its color.</summary>
    [DataValue("The name of its color. For metal, it is the color of what the metal mirrors, and for glass the color of the light that comes through.")]
    public required string Color { get; init; }

    /// <summary>Gets how rough it is.</summary>
    [DataValue("How rough the surface is. 0 is a mirror, 0.3 is satin and 1 is chalk.", Minimum = 0, Maximum = 1)]
    public required float Roughness { get; init; }

    /// <summary>Gets how much of it is metal, or null for none.</summary>
    [DataValue("How much of it is metal. Real things have 0 or 1, and metal under dust something between. Without it, it is no metal.", Minimum = 0, Maximum = 1)]
    public float? Metalness { get; init; }

    /// <summary>Gets how much of it has a clear coat, or null for none.</summary>
    [DataValue("How much of it has a clear, smooth coat, such as the varnish on wood or the paint of a car. Without it, there is none.", Minimum = 0, Maximum = 1)]
    public float? Coat { get; init; }

    /// <summary>Gets what covers it, or null for one color.</summary>
    [DataValue("What covers it: 'wood' with rings and fibers, 'scratches', 'brushed' metal, 'stone', 'cracks' that can glow, 'lava' that moves, or 'gravel', 'grass', 'paving' and 'soil' for the ground. It is worked out while it is drawn, so it has no seams. Without it, there is one color.")]
    public SurfacePattern? Pattern { get; init; }

    /// <summary>Gets the name of the second color of the pattern.</summary>
    [DataValue("The name of the second color of the pattern, such as the dark rings of wood or the gaps between paving stones. It is needed with 'pattern'.")]
    public string? PatternColor { get; init; }

    /// <summary>Gets how strongly the colors of the pattern differ, or null for 1.</summary>
    [DataValue("How strongly the colors of the pattern differ. Without it, this is 1.", Minimum = 0, Maximum = 1)]
    public float? PatternStrength { get; init; }

    /// <summary>Gets how large the pattern is, or null for 0.1.</summary>
    [DataValue("How large the pattern is, in units: a ring of wood, a scratch, a pebble, the height of a row of stones, a plate between cracks, or a bump. Without it, this is 0.1.", Minimum = 0.001, Maximum = 1000)]
    public float? PatternSize { get; init; }

    /// <summary>Gets how deep the bumps are, or null for none.</summary>
    [DataValue("How deep the bumps of the pattern are. 1 is usual. Without a pattern, they make the surface uneven, such as hammered metal. Without it, it is smooth.", Minimum = 0, Maximum = 4)]
    public float? Bumps { get; init; }

    /// <summary>Gets how wet it is, or null for dry.</summary>
    [DataValue("How wet it is. Wet things are darker and smoother, and water stands in the low places of the ground. A game can change it, such as when it rains. Without it, it is dry.", Minimum = 0, Maximum = 1)]
    public float? Wetness { get; init; }

    /// <summary>Gets the name of the color in which it shines by itself.</summary>
    [DataValue("The name of the color in which it shines by itself. With 'cracks' and 'lava', only the cracks do. It is needed with 'glowStrength'.")]
    public string? GlowColor { get; init; }

    /// <summary>Gets how strongly it shines by itself, or null for not at all.</summary>
    [DataValue("How strongly it shines by itself. 1 has its color even in the dark, and more needs a game with bright light. It lights nothing else, so put a lamp beside it. Without it, it does not shine.", Minimum = 0, Maximum = 100)]
    public float? GlowStrength { get; init; }

    /// <summary>Gets how fast lava moves, or null for 1.</summary>
    [DataValue("How fast lava moves. 1 is slow, as real lava with a crust. Without it, this is 1.", Minimum = 0, Maximum = 20)]
    public float? FlowSpeed { get; init; }

    /// <summary>Gets how clear it is, or null for solid.</summary>
    [DataValue("How clear it is: 1 is glass, and less looks as if there was milk in it. Without it, nobody sees through.", Minimum = 0, Maximum = 1)]
    public float? Clearness { get; init; }

    /// <summary>Gets how thick the glass is, or null for 0.1.</summary>
    [DataValue("How thick the glass is, in units. A solid ball is as thick as it is wide, and a bottle only as its wall. Without it, this is 0.1.", Minimum = 0.001, Maximum = 1000)]
    public float? Thickness { get; init; }

    /// <summary>Gets how strongly glass bends what is behind it, or null for 1.</summary>
    [DataValue("How strongly glass bends what is behind it. 0 is not at all, 1 is glass, and 3 is diamond. Without it, this is 1.", Minimum = 0, Maximum = 3)]
    public float? Bending { get; init; }

    /// <summary>Whether a larger or smaller pattern would be seen.</summary>
    internal bool HasPatternSize => Pattern is not null || Bumps is not null;

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("patternColor", PatternColor), ("glowColor", GlowColor)];
    }
}

/// <summary>What covers a material.</summary>
[JsonConverter(typeof(DataEnumConverter<SurfacePattern>))]
public enum SurfacePattern
{
    /// <summary>The rings and fibers of a trunk that lies from left to right in the thing.</summary>
    Wood,

    /// <summary>Thin scratches in all directions.</summary>
    Scratches,

    /// <summary>Very fine lines, such as on brushed steel.</summary>
    Brushed,

    /// <summary>Raw rock.</summary>
    Stone,

    /// <summary>Broken plates with cracks between them, which can glow.</summary>
    Cracks,

    /// <summary>Pebbles.</summary>
    Gravel,

    /// <summary>A short lawn.</summary>
    Grass,

    /// <summary>Rows of cut stones.</summary>
    Paving,

    /// <summary>Crumbs of earth.</summary>
    Soil,

    /// <summary>A dark crust that slowly moves on something hot.</summary>
    Lava,
}
