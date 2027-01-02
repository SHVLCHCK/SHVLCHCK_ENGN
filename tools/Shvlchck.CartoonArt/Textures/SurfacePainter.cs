// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CartoonArt.Textures;

/// <summary>Draws pictures for ground and walls in a few flat tones. They repeat without a visible edge.</summary>
internal static class SurfacePainter
{
    /// <summary>Each pixel is the average of this many points in each direction, for smooth edges.</summary>
    private const int PointsPerPixel = 3;

    /// <summary>Draws every picture of a file.</summary>
    /// <returns>The pictures, by their names.</returns>
    public static IReadOnlyDictionary<string, Image> DrawAll(SurfacesFile file)
    {
        return file.Earth.Select(earth => (earth.Key, Image: Draw(earth.Value, file.Size)))
            .Concat(file.Walls.Select(wall => (wall.Key, Image: Draw(wall.Value, file.Size))))
            .Concat(file.Panels.Select(panel => (panel.Key, Image: Draw(panel.Value, file.Size))))
            .ToDictionary(surface => surface.Key, surface => surface.Image);
    }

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

    /// <summary>Draws a wall with wood and paper.</summary>
    public static Image Draw(PanelSurface panel, int size)
    {
        return Paint(size, place => FindPanel(panel, place));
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

        if (earth.Roots is SurfaceRoots roots && FindRoot(roots, noise, place) is Color root)
        {
            return root;
        }

        // The hills of the noise are around one half, so the shares are measured from both ends.
        float height = noise.GetRough(place, earth.Patches);
        return height < earth.Shares[0] ? earth.Dark
            : height > 1f - earth.Shares[1] ? earth.Light
            : earth.Middle;
    }

    /// <summary>Gives the color of the root at a place, or null when there is only earth.</summary>
    private static Color? FindRoot(SurfaceRoots roots, RepeatingNoise noise, Vector2 place)
    {
        const int First = 1000;

        for (int index = First; index < First + roots.Count; index++)
        {
            // Whole waves fit together where the picture repeats.
            float phase = noise.GetFor(index, 1) * MathF.Tau;
            float winding = (MathF.Sin((place.Y * MathF.Tau) + phase) * 0.7f) + (MathF.Sin((place.Y * MathF.Tau * 3f) + (phase * 2f)) * 0.3f);
            float middle = noise.GetFor(index, 2) + (winding * roots.Winding * (0.4f + (0.6f * noise.GetFor(index, 3))));
            float thickness = 0.75f + (0.25f * MathF.Sin((place.Y * MathF.Tau * 2f) + phase));
            float half = roots.Width / 2f * (0.35f + (0.65f * noise.GetFor(index, 4))) * thickness;
            float side = FindShortWay(new Vector2(place.X - middle, 0f)).X / half;

            if (MathF.Abs(side) < 1.35f)
            {
                return MathF.Abs(side) > 1f ? Darken(roots.Color, 0.6f)
                    : side < -0.25f ? Color.Blend(roots.Color, Color.White, 0.16f)
                    : side > 0.45f ? Darken(roots.Color, 0.25f)
                    : roots.Color;
            }
        }

        return null;
    }

    private static Color FindPanel(PanelSurface panel, Vector2 place)
    {
        const float Rail = 0.05f;
        const float Foot = 0.07f;
        float up = 1f - place.Y;

        if (up > panel.WoodShare + Rail)
        {
            float stripe = place.X * panel.Stripes % 1f;

            // A thin line beside each wide stripe makes it look printed.
            return stripe is < 0.42f or (> 0.52f and < 0.57f) ? panel.Stripe : panel.Paper;
        }

        if (up > panel.WoodShare)
        {
            float inRail = (up - panel.WoodShare) / Rail;
            return inRail > 0.6f ? Color.Blend(panel.Rail, Color.White, 0.2f) : inRail < 0.2f ? Darken(panel.Rail, 0.5f) : panel.Rail;
        }

        if (up < Foot)
        {
            return up > Foot * 0.8f ? Darken(panel.Wood, 0.55f) : Darken(panel.Wood, 0.2f);
        }

        // Each panel is a frame with a deeper field in it: dark where its edge is in the shadow, light where it is not.
        float widthOfPanel = 1f / panel.Panels;
        Vector2 inPanel = new(((place.X * panel.Panels % 1f) - 0.5f) * widthOfPanel, up - ((panel.WoodShare + Foot) / 2f));
        Vector2 half = new((widthOfPanel / 2f) - 0.035f, ((panel.WoodShare - Foot) / 2f) - 0.04f);
        Vector2 outside = Vector2.Abs(inPanel) - half;
        float distance = MathF.Max(outside.X, outside.Y);
        return distance > 0f ? (MathF.Abs(inPanel.X) > (widthOfPanel / 2f) - 0.005f ? Darken(panel.Wood, 0.45f) : panel.Wood)
            : distance < -0.012f ? Darken(panel.Wood, 0.12f)
            : inPanel.Y > 0f && outside.Y > outside.X ? Darken(panel.Wood, 0.5f)
            : Color.Blend(panel.Wood, Color.White, 0.16f);
    }

    private static Pebble CreatePebble(RepeatingNoise noise, int index, float largest)
    {
        float width = largest * (0.35f + (0.65f * noise.GetFor(index, 1)));
        return new Pebble(
            new Vector2(noise.GetFor(index, 2), noise.GetFor(index, 3)), new Vector2(width, width * (0.6f + (0.3f * noise.GetFor(index, 4)))));
    }

    private static Color FindStone(WallSurface wall, RepeatingNoise noise, Vector2 place)
    {
        if (wall.IsUpright == true)
        {
            place = new Vector2(place.Y, place.X);
        }

        float unevenness = wall.Unevenness ?? 1f;
        float down = place.Y * wall.Rows;
        int row = Math.Min((int)down, wall.Rows - 1);

        // Every second row begins half a stone later, and the borders between stones are a little uneven.
        float along = (place.X * wall.StonesInARow) + (row % 2 * (wall.Shift ?? 0.5f));
        float moved = 0.4f * unevenness;
        int stone = (int)MathF.Floor(along + ((GetBorder(noise, wall, row, (int)MathF.Round(along)) - 0.5f) * moved));
        float left = stone - ((GetBorder(noise, wall, row, stone) - 0.5f) * moved);
        float right = stone + 1f - ((GetBorder(noise, wall, row, stone + 1) - 0.5f) * moved);
        float rowsPerStone = (float)wall.Rows / wall.StonesInARow;
        float uneven = (noise.GetRough(place, wall.Rows * 2) - 0.5f) * 0.16f * unevenness;
        float round = 0.04f + (0.14f * unevenness);

        // How far it is to the edge of the stone, measured in rows. Corners are round.
        Vector2 half = new((right - left) * rowsPerStone / 2f, 0.5f);
        Vector2 fromMiddle = new((along - ((left + right) / 2f)) * rowsPerStone, down - row - 0.5f);
        Vector2 outside = Vector2.Abs(fromMiddle) - half + new Vector2((wall.Gap / 2f) + round);
        float distance = Vector2.Max(outside, Vector2.Zero).Length() + MathF.Min(MathF.Max(outside.X, outside.Y), 0f) - round + uneven;

        if (distance > 0f)
        {
            return wall.GapColor;
        }

        int number = (row * 97) + (((stone % wall.StonesInARow) + wall.StonesInARow) % wall.StonesInARow);
        int chosen = wall.IsChecked == true ? row + stone + wall.StonesInARow : (int)(noise.GetFor(number, 7) * wall.Stones.Count);
        Color color = wall.Stones[chosen % wall.Stones.Count];

        if (wall.Grain is float grain && noise.Get(new Vector2(place.X, place.Y * 8f % 1f), wall.Rows * 2) > 0.62f)
        {
            color = Darken(color, grain * 0.35f);
        }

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
