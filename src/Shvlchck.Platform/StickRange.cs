// 261226_code
// 261226_documentation
namespace Shvlchck.Platform;

/// <summary>Says how strong a movement of a stick or trigger is.</summary>
internal static class StickRange
{
    /// <summary>A stick at rest is rarely exactly in the middle, so small movements do not count.</summary>
    private const float IgnoredMovement = 0.2f;

    /// <param name="part">How far it is moved, where 1 is the whole way.</param>
    /// <returns>From 0 where the ignored movements end to 1 for the whole way.</returns>
    public static float ToStrength(float part)
    {
        return Math.Clamp((part - IgnoredMovement) / (1f - IgnoredMovement), 0f, 1f);
    }
}
