// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>What covers a <see cref="Material"/>. The graphics card works it out from formulas, so it needs no picture and has no seams.</summary>
/// <remarks>
/// Each one goes from <see cref="Material.Color"/> to <see cref="Material.PatternColor"/>. What is smaller than a pixel becomes its average
/// color and makes the surface rougher.
/// </remarks>
public enum MaterialPattern
{
    /// <summary>One color. <see cref="Material.Bumps"/> make it uneven, such as hammered metal or leather.</summary>
    Plain,

    /// <summary>The rings and fibers of a trunk that lies along the X axis of the thing.</summary>
    Wood,

    /// <summary>Thin scratches in all directions.</summary>
    Scratches,

    /// <summary>Very fine lines along the X axis of the thing, which draw every light out across them.</summary>
    Brushed,

    /// <summary>Raw rock with grains and large spots.</summary>
    Stone,

    /// <summary>Broken plates. The cracks between them have the <see cref="Material.GlowColor"/>.</summary>
    Cracks,

    /// <summary>Pebbles in two sizes with dark gaps. This and the next three are made for the ground.</summary>
    Gravel,

    /// <summary>A short lawn, seen as a surface. It has no blades that stand up.</summary>
    Grass,

    /// <summary>Rows of cut stones. The gaps between them have the <see cref="Material.PatternColor"/>.</summary>
    Paving,

    /// <summary>Crumbs of earth with a few small stones.</summary>
    Soil,

    /// <summary>A dark crust that slowly moves on something hot. The cracks have the <see cref="Material.GlowColor"/>.</summary>
    Lava,
}
