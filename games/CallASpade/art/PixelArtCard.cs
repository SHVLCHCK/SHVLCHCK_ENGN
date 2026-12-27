// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>
/// Draws the 4 of the shovel as pixel art: a shovel in the earth of a snowy field on a winter evening. It has half as many pixels as the
/// other cards, and each is drawn as a square of 2 by 2, so that its edges stay sharp.
/// </summary>
internal static class PixelArtCard
{
    public const int Number = 4;
    private const int PixelSize = 2;
    private const int Width = CardArt.Width / PixelSize;
    private const int Height = CardArt.Height / PixelSize;

    /// <summary>How large the number is. Each of its squares is as many pixels wide and high.</summary>
    private const int NumberSquare = 3;

    private static readonly Dictionary<char, Color> Colors = new()
    {
        ['k'] = Palette.FromBytes(0x1d, 0x1a, 0x2b),
        ['w'] = Palette.FromBytes(0x6e, 0x43, 0x28),
        ['W'] = Palette.FromBytes(0xa8, 0x70, 0x42),
        ['l'] = Palette.FromBytes(0xd9, 0xa0, 0x66),
        ['b'] = Palette.FromBytes(0x24, 0x4f, 0x86),
        ['B'] = Palette.FromBytes(0x3f, 0x7f, 0xbf),
        ['S'] = Palette.FromBytes(0x9b, 0xd0, 0xf0),
    };

    private static readonly Color[] SkyColors =
    [
        Palette.FromBytes(0x2b, 0x33, 0x5c), Palette.FromBytes(0x45, 0x4b, 0x7d), Palette.FromBytes(0x7a, 0x62, 0x94),
        Palette.FromBytes(0xc4, 0x7f, 0x8d), Palette.FromBytes(0xf0, 0xb0, 0x7f),
    ];

    private static readonly Color Paper = Palette.Paper;
    private static readonly Color Ink = Palette.FromBytes(0x1d, 0x1a, 0x2b);
    private static readonly Color FarHill = Palette.FromBytes(0x6a, 0x78, 0xa8);
    private static readonly Color Snow = Palette.FromBytes(0xe9, 0xf1, 0xfb);
    private static readonly Color SnowShade = Palette.FromBytes(0xa9, 0xbd, 0xe0);
    private static readonly Color Earth = Palette.FromBytes(0x6b, 0x45, 0x2f);
    private static readonly Color EarthLight = Palette.FromBytes(0x93, 0x63, 0x3e);
    private static readonly Color EarthDark = Palette.FromBytes(0x45, 0x2b, 0x24);

    /// <summary>The number, one square for each sign.</summary>
    private static readonly string[] NumberSquares =
    [
        ".....####",
        "....#####",
        "...######",
        "..###.###",
        ".###..###",
        "###...###",
        "###...###",
        "#########",
        "#########",
        "......###",
        "......###",
        "......###",
    ];

    /// <summary>The shovel. Its blade is half in the earth. A letter is a color, and a dot is nothing.</summary>
    private static readonly string[] Shovel =
    [
        "...kkkkkkkkkk...",
        "..kllllllllWWk..",
        "..klWWWWWWWWwk..",
        "..kWkkkkkkkkwk..",
        "..kWk..kk..kwk..",
        "..kWWkkllkkwwk..",
        "...kkWWlWwwkk...",
        ".....kklWkk.....",
        "......klWk......",
        "......klWk......",
        "......klwk......",
        "......klWk......",
        "......klWk......",
        "......kWwk......",
        "......klWk......",
        "......klWk......",
        ".....kklWkk.....",
        "...kkSSkkbbkk...",
        "..kSSBBkkBBbbk..",
        "..kSBBBBBBBBbk..",
        "..kSBBBBBBBBbk..",
        "..kSBBBBBBBBbk..",
        "..kSBBBBBBBBbk..",
        "..kBBBBBBBBbbk..",
        "..kBBBBBBBBbbk..",
        "..kBBBBBBBBbbk..",
    ];

    public static void Draw(Canvas canvas)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                SetPixel(canvas, x, y, ChooseGround(x, y));
            }
        }

        DrawSigns(canvas, Shovel, left: 24, top: 44, squareSize: 1, Colors);
        DrawEarthInFront(canvas);
        DrawNumber(canvas);
    }

    /// <summary>The card without the shovel and the number: paper, a line, and the picture inside it.</summary>
    private static Color ChooseGround(int x, int y)
    {
        int border = Math.Min(Math.Min(x, Width - 1 - x), Math.Min(y, Height - 1 - y));
        return border < 3 ? Paper
            : border == 3 ? Ink
            : ChooseLandscape(x, y);
    }

    private static Color ChooseLandscape(int x, int y)
    {
        int farHill = 47 + (int)MathF.Round(3f * MathF.Sin((x + 6) * 0.13f));
        int field = 55 + (int)MathF.Round(2f * MathF.Sin((x + 30) * 0.09f));

        if (y < farHill)
        {
            return ChooseSky(x, y);
        }

        if (y < field)
        {
            return FarHill;
        }

        // Every second pixel makes the edge of a shadow softer.
        bool isShade = y > field + 6 && y < field + 10 && (x + y) % 2 == 0;
        return isShade || y >= field + 10 ? SnowShade : Snow;
    }

    /// <summary>The sky goes from night to evening in few colors. A pattern of pixels mixes two of them.</summary>
    private static Color ChooseSky(int x, int y)
    {
        bool isStar = y < 40 && (x * 31 + y * 17) % 211 == 0;

        if (isStar)
        {
            return Snow;
        }

        float place = (y - 4) / 46f * (SkyColors.Length - 1);
        int index = Math.Clamp((int)place, 0, SkyColors.Length - 2);
        float share = place - index;
        float limit = ((x % 2 * 2) + (y % 2 * (x % 2 == 0 ? 3 : -1)) + 0.5f) / 4f;
        return SkyColors[share > limit ? index + 1 : index];
    }

    /// <summary>The heap of earth around the blade.</summary>
    private static void DrawEarthInFront(Canvas canvas)
    {
        for (int x = 10; x < Width - 10; x++)
        {
            float fromMiddle = (x - 31.5f) / 21f;
            int top = 67 + (int)MathF.Round((fromMiddle * fromMiddle * 13f) + (x % 5 == 0 ? 1f : 0f));

            for (int y = top; y < 82; y++)
            {
                SetPixel(canvas, x, y, ChooseEarth(x, y, top));
            }
        }
    }

    private static Color ChooseEarth(int x, int y, int top)
    {
        int grain = ((x * 7) + (y * 13)) % 17;
        return y == top ? EarthLight
            : y == 81 || grain == 0 ? EarthDark
            : grain is 5 or 6 && y < top + 7 ? EarthLight
            : Earth;
    }

    /// <summary>The number has a light body and a dark line around it, so that it can be read on every sky.</summary>
    private static void DrawNumber(Canvas canvas)
    {
        const int left = 18;
        const int top = 6;
        Dictionary<char, Color> dark = new() { ['#'] = Ink };
        Dictionary<char, Color> light = new() { ['#'] = Paper };

        for (int y = -2; y <= 2; y++)
        {
            for (int x = -2; x <= 2; x++)
            {
                DrawSigns(canvas, NumberSquares, left + x, top + y, NumberSquare, dark);
            }
        }

        DrawSigns(canvas, NumberSquares, left, top, NumberSquare, light);
    }

    private static void DrawSigns(Canvas canvas, string[] rows, int left, int top, int squareSize, Dictionary<char, Color> colors)
    {
        for (int y = 0; y < rows.Length * squareSize; y++)
        {
            string row = rows[y / squareSize];

            for (int x = 0; x < row.Length * squareSize; x++)
            {
                if (colors.TryGetValue(row[x / squareSize], out Color color))
                {
                    SetPixel(canvas, left + x, top + y, color);
                }
            }
        }
    }

    private static void SetPixel(Canvas canvas, int x, int y, Color color)
    {
        for (int row = 0; row < PixelSize; row++)
        {
            for (int column = 0; column < PixelSize; column++)
            {
                canvas.SetPixel((x * PixelSize) + column, (y * PixelSize) + row, color);
            }
        }
    }
}
