// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Paints square pieces of ground that fit together on all sides. They are gray, and the ground gives them their color.</summary>
internal static class GroundPicture
{
    private const int Pixels = 256;

    /// <summary>Paints round stones of different sizes, as on the ground of a lake.</summary>
    public static Image PaintPebbles()
    {
        const int StonesPerSide = 13;
        return Paint(StonesPerSide, isInRows: false, gap: 0.16f, darkest: 0.62f, differences: 0.3f);
    }

    /// <summary>Paints the stones of an old yard, which lie in rows.</summary>
    public static Image PaintCobbles()
    {
        const int StonesPerSide = 8;
        return Paint(StonesPerSide, isInRows: true, gap: 0.15f, darkest: 0.5f, differences: 0.32f);
    }

    /// <summary>Paints square tiles with lines between them. The lines cross in the middle, so that the corner is a plain tile.</summary>
    public static Image PaintTiles()
    {
        const int TilesPerSide = 4;
        const float LineWidth = 0.05f;
        Image image = new(Pixels, Pixels);

        for (int y = 0; y < Pixels; y++)
        {
            for (int x = 0; x < Pixels; x++)
            {
                Vector2 place = (new Vector2(x + 0.5f, y + 0.5f) / Pixels * TilesPerSide) + new Vector2(0.5f);
                Vector2 inTile = new(place.X - MathF.Floor(place.X), place.Y - MathF.Floor(place.Y));
                float toLine = MathF.Min(MathF.Min(inTile.X, 1f - inTile.X), MathF.Min(inTile.Y, 1f - inTile.Y));
                float tile = 0.94f + (0.06f * HeightNoise.FindChance((int)place.X % TilesPerSide, (int)place.Y % TilesPerSide));
                float gray = float.Lerp(0.66f, tile, HeightNoise.Smooth(toLine / LineWidth));
                image.SetPixel(x, y, new Color(gray, gray, gray));
            }
        }

        return image;
    }

    /// <summary>Every stone has a middle that chance moves a little. Where two stones are equally near, there is a gap.</summary>
    private static Image Paint(int stonesPerSide, bool isInRows, float gap, float darkest, float differences)
    {
        Image image = new(Pixels, Pixels);

        for (int y = 0; y < Pixels; y++)
        {
            for (int x = 0; x < Pixels; x++)
            {
                Vector2 place = new Vector2(x + 0.5f, y + 0.5f) / Pixels * stonesPerSide;
                (float nearest, float next, float chance) = FindStone(place, stonesPerSide, isInRows);
                float round = HeightNoise.Smooth((next - nearest) / (2f * gap));
                float stone = 1f - (differences * chance) - (0.12f * nearest);
                float gray = float.Lerp(darkest * stone, stone, round);
                image.SetPixel(x, y, new Color(gray, gray, gray));
            }
        }

        return image;
    }

    private static (float Nearest, float Next, float Chance) FindStone(Vector2 place, int stonesPerSide, bool isInRows)
    {
        float nearest = float.MaxValue;
        float next = float.MaxValue;
        float chance = 0f;
        int column = (int)place.X;
        int row = (int)place.Y;

        for (int y = row - 1; y <= row + 1; y++)
        {
            for (int x = column - 2; x <= column + 2; x++)
            {
                // The stones begin again at the other side.
                int stoneX = (x + stonesPerSide) % stonesPerSide;
                int stoneY = (y + stonesPerSide) % stonesPerSide;
                float moves = isInRows ? 0.36f : 0.8f;
                float shift = isInRows && stoneY % 2 == 1 ? 0.5f : 0f;
                Vector2 chances = new(HeightNoise.FindChance(stoneX, stoneY), HeightNoise.FindChance(stoneX + 91, stoneY + 37));
                Vector2 middle = new Vector2(x + 0.5f + shift, y + 0.5f) + ((chances - new Vector2(0.5f)) * moves);
                float distance = Vector2.Distance(place, middle);

                if (distance < nearest)
                {
                    (next, nearest) = (nearest, distance);
                    chance = HeightNoise.FindChance(stoneX + 13, stoneY + 7);
                }
                else
                {
                    next = MathF.Min(next, distance);
                }
            }
        }

        return (nearest, next, chance);
    }
}
