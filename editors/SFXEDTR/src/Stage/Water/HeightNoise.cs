// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Heights that change softly from place to place, and are always the same at one place.</summary>
internal static class HeightNoise
{
    /// <summary>Gives a height from 0 to 1. Hills and dips are about one unit apart.</summary>
    public static float Find(Vector2 place)
    {
        int left = (int)MathF.Floor(place.X);
        int top = (int)MathF.Floor(place.Y);
        float shareX = Smooth(place.X - left);
        float shareY = Smooth(place.Y - top);
        float upper = float.Lerp(FindChance(left, top), FindChance(left + 1, top), shareX);
        float lower = float.Lerp(FindChance(left, top + 1), FindChance(left + 1, top + 1), shareX);
        return float.Lerp(upper, lower, shareY);
    }

    /// <summary>The same with smaller hills on the large ones, also from 0 to 1.</summary>
    public static float FindRough(Vector2 place)
    {
        Vector2 second = new(17.3f, 5.1f);
        Vector2 third = new(3.7f, 41.9f);
        return (Find(place) * 0.57f) + (Find((place * 2.1f) + second) * 0.29f) + (Find((place * 4.3f) + third) * 0.14f);
    }

    /// <summary>Goes softly from 0 to 1. Everything outside stays at 0 or 1.</summary>
    public static float Smooth(float share)
    {
        share = Math.Clamp(share, 0f, 1f);
        return share * share * (3f - (2f * share));
    }

    /// <summary>Gives a number from 0 to 1 for a point, always the same one.</summary>
    public static float FindChance(int x, int y)
    {
        uint number = unchecked((uint)((x * 374761393) + (y * 668265263)));
        number = unchecked((number ^ (number >> 13)) * 1274126177u);
        return ((number ^ (number >> 16)) & 0xFFFF) / 65535f;
    }
}
