// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.TopDown;

/// <summary>Turns a side into a direction, such as for finding what is in front of somebody.</summary>
public static class FacingExtensions
{
    /// <summary>Gives the way over the ground to a side, one tile long. Y points up.</summary>
    /// <param name="facing">The side.</param>
    /// <returns>The way.</returns>
    public static Vector2 GetDirection(this Facing facing)
    {
        return facing switch
        {
            Facing.Up => new Vector2(0f, 1f),
            Facing.Left => new Vector2(-1f, 0f),
            Facing.Right => new Vector2(1f, 0f),
            _ => new Vector2(0f, -1f),
        };
    }
}
