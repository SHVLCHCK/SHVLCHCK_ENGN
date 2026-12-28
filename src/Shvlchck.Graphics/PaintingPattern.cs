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
}
