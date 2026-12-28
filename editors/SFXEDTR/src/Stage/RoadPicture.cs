// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Paints one square piece of a wet road. Pieces fit together on all sides.</summary>
internal static class RoadPicture
{
    /// <summary>From here on, the height of the ground is a puddle.</summary>
    private const float PuddleBegin = 0.52f;

    /// <summary>How much higher the ground is where a puddle has its full shine, so that its edge is soft.</summary>
    private const float PuddleEdge = 0.1f;

    /// <summary>How much single stones differ in brightness.</summary>
    private const float Roughness = 0.35f;

    /// <summary>Paints it. The more see-through a pixel is, the more is mirrored there.</summary>
    public static Image Paint(RoadEntry road, int pixels)
    {
        Image image = new(pixels, pixels);
        int puddlesPerSide = Math.Max((int)MathF.Round(road.Width / road.PuddleSize), 1);

        for (int y = 0; y < pixels; y++)
        {
            for (int x = 0; x < pixels; x++)
            {
                Vector2 place = new Vector2(x, y) / pixels;
                float ground = (FindHeight(place, puddlesPerSide) * 0.7f) + (FindHeight(place, puddlesPerSide * 3) * 0.3f);
                float puddle = Math.Clamp((ground - PuddleBegin) / PuddleEdge, 0f, 1f);
                float stone = 1f + (Roughness * (1f - puddle) * (FindChance(x, y, pixels) - 0.5f));
                Color color = new(road.Color.Red * stone, road.Color.Green * stone, road.Color.Blue * stone);
                image.SetPixel(x, y, color with { Alpha = 1f - float.Lerp(road.WetShine, road.PuddleShine, puddle) });
            }
        }

        return image;
    }

    /// <summary>Gives a height from 0 to 1 that changes softly between the points of a grid.</summary>
    private static float FindHeight(Vector2 place, int points)
    {
        Vector2 onGrid = place * points;
        int left = (int)onGrid.X;
        int top = (int)onGrid.Y;
        float shareX = Smooth(onGrid.X - left);
        float shareY = Smooth(onGrid.Y - top);
        float upper = float.Lerp(FindChance(left, top, points), FindChance(left + 1, top, points), shareX);
        float lower = float.Lerp(FindChance(left, top + 1, points), FindChance(left + 1, top + 1, points), shareX);
        return float.Lerp(upper, lower, shareY);
    }

    private static float Smooth(float share)
    {
        return share * share * (3f - (2f * share));
    }

    /// <summary>Gives a number from 0 to 1 for a point, always the same one. It begins again after the last point.</summary>
    private static float FindChance(int x, int y, int points)
    {
        uint number = unchecked((uint)(((x % points) * 374761393) + ((y % points) * 668265263) + (points * 69069)));
        number = unchecked((number ^ (number >> 13)) * 1274126177u);
        return ((number ^ (number >> 16)) & 0xFFFF) / 65535f;
    }
}
