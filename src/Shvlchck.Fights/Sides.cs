// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Right and left, for a fight that is seen from the side.</summary>
internal static class Sides
{
    /// <summary>Gives -1 for the left and 1 for the right. Somebody who aims exactly up or down looks to the right.</summary>
    public static float Of(Vector2 direction)
    {
        return direction.X < 0f ? -1f : 1f;
    }
}

/// <summary>The way up and down again of a jump or a throw, as a height for each moment.</summary>
internal static class Arc
{
    /// <summary>Says how high it is after a part of the time. The top is in the middle.</summary>
    /// <param name="tilesHigh">The height of the top.</param>
    /// <param name="progress">How much of the time is over, from 0 to 1.</param>
    public static float GetHeight(float tilesHigh, float progress)
    {
        return 4f * tilesHigh * progress * (1f - progress);
    }
}
