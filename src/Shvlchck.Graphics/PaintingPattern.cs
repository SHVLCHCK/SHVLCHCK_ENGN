// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics;

/// <summary>What a <see cref="Painting"/> shows. The graphics card works it out with a formula, so it is sharp at any size.</summary>
/// <remarks>PaintingPatterns.hlsli has the formulas and uses the same numbers.</remarks>
public enum PaintingPattern
{
    /// <summary>A soft ball of smoke with lumps that roll. With <see cref="Painting.Heat"/>, it is fire.</summary>
    Cloud = 0,

    /// <summary>Light that gets weaker toward its edge.</summary>
    Glow = 1,

    /// <summary>A ring that is sharp outside and soft inside, such as the front of a blast.</summary>
    Ring = 2,

    /// <summary>A star whose rays get thin toward their tips.</summary>
    Star = 3,

    /// <summary>Burned ground with a ragged edge. With <see cref="Painting.Heat"/>, its middle still glows.</summary>
    /// <remarks>4 and 5 are bands, which only <see cref="Ribbon"/> uses.</remarks>
    Scorch = 6,

    /// <summary>Lines that run from the middle to all sides and break into smaller ones, as in ground that something heavy hit.</summary>
    Crack = 7,

    /// <summary>The hole of a bullet, with a pale ring and short cracks.</summary>
    Hole = 8,

    /// <summary>A circle that fills from its middle, to warn of a hit. <see cref="Painting.Detail"/> says how full it is.</summary>
    Circle = 9,

    /// <summary>A piece of a circle that points to the right and fills from its corner. <see cref="Painting.Opening"/> says how wide it is.</summary>
    Slice = 10,

    /// <summary>A strip that fills from its left end to the right.</summary>
    Strip = 11,

    /// <summary>Lines that run from all sides toward the middle, which stays free. In 3D, they lie in front of everything.</summary>
    Lines = 12,
}
