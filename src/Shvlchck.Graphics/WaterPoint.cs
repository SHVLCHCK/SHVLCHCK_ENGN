// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>What the surface of water is like at one place and moment, such as for something that floats there.</summary>
/// <param name="Height">The Y of the surface.</param>
/// <param name="Slope">How much it rises along X and along Z. 0 is level, and 1 rises one unit on each unit.</param>
/// <param name="Velocity">How fast the water itself moves, in units each second.</param>
public readonly record struct WaterPoint(float Height, Vector2 Slope, Vector3 Velocity)
{
    /// <summary>Gets which way the surface faces. It has a length of 1.</summary>
    public Vector3 Normal => Vector3.Normalize(new Vector3(-Slope.X, 1f, -Slope.Y));
}
