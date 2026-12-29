// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>One of the points that a <see cref="River"/> goes through, from its beginning to its end.</summary>
/// <param name="Position">Where the middle of the river is. The Y is the height of the water.</param>
/// <param name="Width">How wide the river is here. The water is faster where it is narrow.</param>
public readonly record struct RiverPoint(Vector3 Position, float Width)
{
    /// <summary>Gets how far the water falls here, straight down. It goes on that much lower. Without a waterfall, this is 0.</summary>
    public float Fall { get; init; }
}

/// <summary>A rock in a <see cref="River"/>. The water goes around it and leaves foam behind it. The game draws the rock itself.</summary>
/// <param name="Place">The X and Z of its middle.</param>
/// <param name="Radius">How wide it is at the height of the water, from its middle to its edge.</param>
public readonly record struct RiverRock(Vector2 Place, float Radius);

/// <summary>A place in the middle of a <see cref="River"/>, such as to build its banks.</summary>
/// <param name="Position">Where it is. The Y is the height of the water.</param>
/// <param name="Direction">The X and Z of the way of the river there. It has a length of 1.</param>
/// <param name="Width">How wide the river is there.</param>
public readonly record struct RiverPlace(Vector3 Position, Vector2 Direction, float Width);
