// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Works out the picture of round lumps from which clouds get their shape. It can be repeated in all directions without a seam.</summary>
/// <remarks>Red is how high a lump is, and green and blue are how steep it gets to the right and up. 0.5 is level.</remarks>
internal static class LumpsPicture
{
    private const int Pixels = 256;

    /// <summary>How many lumps are side by side in the largest of three sizes. The others have twice and four times as many.</summary>
    private const int LargestLumps = 6;

    /// <summary>How often each place gets the average of itself and its neighbors.</summary>
    private const int Smoothings = 5;

    /// <summary>Makes the steepness easy to see for a shader. More would be cut off.</summary>
    private const float SteepnessScale = 9f;

    public static Image Create()
    {
        float[] heights = FindHeights();
        Image image = new(Pixels, Pixels);

        for (int y = 0; y < Pixels; y++)
        {
            for (int x = 0; x < Pixels; x++)
            {
                float toRight = GetHeight(heights, x + 1, y) - GetHeight(heights, x - 1, y);
                float toBottom = GetHeight(heights, x, y + 1) - GetHeight(heights, x, y - 1);
                image.SetPixel(
                    x, y, new Core.Color(GetHeight(heights, x, y), ToPart(toRight), ToPart(toBottom)));
            }
        }

        return image;
    }

    private static float ToPart(float steepness)
    {
        return Math.Clamp(0.5f + (steepness * SteepnessScale / 2f), 0f, 1f);
    }

    private static float GetHeight(float[] heights, int x, int y)
    {
        const int Last = Pixels - 1;
        return heights[((y & Last) * Pixels) + (x & Last)];
    }

    /// <summary>Adds up three sizes of lumps, and stretches the result so that it goes from 0 to 1.</summary>
    private static float[] FindHeights()
    {
        float[] heights = new float[Pixels * Pixels];

        for (int y = 0; y < Pixels; y++)
        {
            for (int x = 0; x < Pixels; x++)
            {
                Vector2 place = new Vector2(x + 0.5f, y + 0.5f) / Pixels;
                heights[(y * Pixels) + x] = (FindLump(place, LargestLumps) * 0.6f)
                    + (FindLump(place, LargestLumps * 2) * 0.27f)
                    + (FindLump(place, LargestLumps * 4) * 0.13f);
            }
        }

        for (int round = 0; round < Smoothings; round++)
        {
            heights = Smooth(heights);
        }

        float lowest = heights.Min();
        float range = heights.Max() - lowest;

        for (int index = 0; index < heights.Length; index++)
        {
            heights[index] = (heights[index] - lowest) / range;
        }

        return heights;
    }

    /// <summary>Lumps that meet in a sharp line would look like stones.</summary>
    private static float[] Smooth(float[] heights)
    {
        float[] smoothed = new float[heights.Length];

        for (int y = 0; y < Pixels; y++)
        {
            for (int x = 0; x < Pixels; x++)
            {
                float sides = GetHeight(heights, x - 1, y) + GetHeight(heights, x + 1, y)
                    + GetHeight(heights, x, y - 1) + GetHeight(heights, x, y + 1);
                smoothed[(y * Pixels) + x] = (GetHeight(heights, x, y) + sides) / 5f;
            }
        }

        return smoothed;
    }

    /// <summary>Every field of a grid has the middle of one lump somewhere. The nearest one decides how high a place is.</summary>
    private static float FindLump(Vector2 place, int lumps)
    {
        Vector2 onGrid = place * lumps;
        int left = (int)MathF.Floor(onGrid.X);
        int top = (int)MathF.Floor(onGrid.Y);
        float nearest = float.PositiveInfinity;

        for (int y = top - 1; y <= top + 1; y++)
        {
            for (int x = left - 1; x <= left + 1; x++)
            {
                nearest = MathF.Min(nearest, Vector2.DistanceSquared(onGrid, new Vector2(x, y) + FindMiddle(x, y, lumps)));
            }
        }

        // Half a ball: round on top, and steep where two of them meet.
        return MathF.Sqrt(MathF.Max(1f - (nearest * 0.8f), 0f));
    }

    private static Vector2 FindMiddle(int x, int y, int lumps)
    {
        uint number = ((uint)((x + lumps) % lumps) * 374761393u) + ((uint)((y + lumps) % lumps) * 668265263u) + ((uint)lumps * 2246822519u);
        return new Vector2(FindChance(number), FindChance(number + 1013904223u));
    }

    /// <summary>Gives a number from 0 to 1 that looks like chance, but is always the same.</summary>
    private static float FindChance(uint number)
    {
        number = (number ^ (number >> 15)) * 2246822519u;
        number = (number ^ (number >> 13)) * 3266489917u;
        return ((number ^ (number >> 16)) & 0xFFFFFF) / 16777215f;
    }
}
