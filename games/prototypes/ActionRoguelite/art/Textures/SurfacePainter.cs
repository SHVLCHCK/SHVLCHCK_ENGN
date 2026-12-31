// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Art.Textures;

/// <summary>Draws pictures for ground and walls in a few flat tones. They repeat without a visible edge.</summary>
internal static class SurfacePainter
{
    /// <summary>Each pixel is the average of this many points in each direction, for smooth edges.</summary>
    private const int PointsPerPixel = 3;

    /// <summary>Draws earth.</summary>
    public static Image Draw(EarthSurface earth, int size)
    {
        RepeatingNoise noise = new(earth.Seed);
        Pebble[] pebbles = [.. Enumerable.Range(0, earth.Pebbles).Select(index => CreatePebble(noise, index, earth.PebbleSize))];
        return Paint(size, place => FindEarth(earth, noise, pebbles, place));
    }

    /// <summary>Draws a wall.</summary>
    public static Image Draw(WallSurface wall, int size)
    {
        RepeatingNoise noise = new(wall.Seed);
        return Paint(size, place => FindStone(wall, noise, place));
    }

    private static Image Paint(int size, Func<Vector2, Color> findColor)
    {
        Color[] colors = new Color[size * size];

        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                colors[(y * size) + x] = FindAverage(new Vector2(x, y), size, findColor);
            }
        });

        Image image = new(size, size);

        for (int index = 0; index < colors.Length; index++)
        {
            image.SetPixel(index % size, index / size, colors[index]);
        }

        return image;
    }

    private static Color FindAverage(Vector2 pixel, int size, Func<Vector2, Color> findColor)
    {
        Vector3 sum = Vector3.Zero;

        for (int index = 0; index < PointsPerPixel * PointsPerPixel; index++)
        {
            Vector2 inside = new Vector2((index % PointsPerPixel) + 0.5f, (index / PointsPerPixel) + 0.5f) / PointsPerPixel;
            Color color = findColor((pixel + inside) / size);
            sum += new Vector3(color.Red, color.Green, color.Blue);
        }

        sum /= PointsPerPixel * PointsPerPixel;
        return new Color(sum.X, sum.Y, sum.Z);
    }

    private static Color FindEarth(EarthSurface earth, RepeatingNoise noise, Pebble[] pebbles, Vector2 place)
    {
        foreach (Pebble pebble in pebbles)
        {
            Vector2 way = FindShortWay(place - pebble.Middle) / pebble.Size;
            float share = way.Length();

            if (share < 1f)
            {
                // The rim is a dark line, and the upper part takes the light.
                return share > 0.78f ? Darken(earth.Dark, 0.35f)
                    : way.Y < -0.15f ? Color.Blend(earth.PebbleColor, Color.White, 0.18f)
                    : earth.PebbleColor;
            }
        }

        // The hills of the noise are around one half, so the shares are measured from both ends.
        float height = noise.GetRough(place, earth.Patches);
        return height < earth.Shares[0] ? earth.Dark
            : height > 1f - earth.Shares[1] ? earth.Light
            : earth.Middle;
    }

    private static Pebble CreatePebble(RepeatingNoise noise, int index, float largest)
    {
        float width = largest * (0.35f + (0.65f * noise.GetFor(index, 1)));
        return new Pebble(
            new Vector2(noise.GetFor(index, 2), noise.GetFor(index, 3)), new Vector2(width, width * (0.6f + (0.3f * noise.GetFor(index, 4)))));
    }

    private static Color FindStone(WallSurface wall, RepeatingNoise noise, Vector2 place)
    {
        float down = place.Y * wall.Rows;
        int row = Math.Min((int)down, wall.Rows - 1);

        // Every second row begins half a stone later, and the borders between stones are a little uneven.
        float along = (place.X * wall.StonesInARow) + (row % 2 * 0.5f);
        int stone = (int)MathF.Floor(along + ((GetBorder(noise, wall, row, (int)MathF.Round(along)) - 0.5f) * 0.4f));
        float left = stone - ((GetBorder(noise, wall, row, stone) - 0.5f) * 0.4f);
        float right = stone + 1f - ((GetBorder(noise, wall, row, stone + 1) - 0.5f) * 0.4f);
        float rowsPerStone = (float)wall.Rows / wall.StonesInARow;
        float uneven = (noise.GetRough(place, wall.Rows * 2) - 0.5f) * 0.16f;

        // How far it is to the edge of the stone, measured in rows. Corners are round.
        Vector2 half = new((right - left) * rowsPerStone / 2f, 0.5f);
        Vector2 fromMiddle = new((along - ((left + right) / 2f)) * rowsPerStone, down - row - 0.5f);
        Vector2 outside = Vector2.Abs(fromMiddle) - half + new Vector2((wall.Gap / 2f) + 0.18f);
        float distance = Vector2.Max(outside, Vector2.Zero).Length() + MathF.Min(MathF.Max(outside.X, outside.Y), 0f) - 0.18f + uneven;

        if (distance > 0f)
        {
            return wall.GapColor;
        }

        int number = (row * 97) + (((stone % wall.StonesInARow) + wall.StonesInARow) % wall.StonesInARow);
        Color color = wall.Stones[(int)(noise.GetFor(number, 7) * wall.Stones.Count) % wall.Stones.Count];
        bool isUpperEdge = distance > -0.13f && fromMiddle.Y < 0.05f;
        bool isLowerEdge = distance > -0.13f && fromMiddle.Y > 0.12f;
        return isUpperEdge ? Color.Blend(color, Color.White, wall.Edges * 0.5f) : isLowerEdge ? Darken(color, wall.Edges) : color;
    }

    private static float GetBorder(RepeatingNoise noise, WallSurface wall, int row, int stone)
    {
        return noise.GetFor((row * 131) + (((stone % wall.StonesInARow) + wall.StonesInARow) % wall.StonesInARow), 5);
    }

    /// <summary>In a picture that repeats, a pebble at the right edge is also near the left one.</summary>
    private static Vector2 FindShortWay(Vector2 way)
    {
        return way - new Vector2(MathF.Round(way.X), MathF.Round(way.Y));
    }

    private static Color Darken(Color color, float amount)
    {
        return Color.Blend(color, Color.Black, amount);
    }

    private readonly record struct Pebble(Vector2 Middle, Vector2 Size);
}
