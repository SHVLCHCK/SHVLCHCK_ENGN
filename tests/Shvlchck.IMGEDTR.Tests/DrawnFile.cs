// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>A small house that a test draws, as somebody would in a paint program.</summary>
internal static class DrawnFile
{
    private static readonly Color Roof = new(0.7f, 0.2f, 0.15f);
    private static readonly Color Wall = new(0.9f, 0.8f, 0.6f);
    private static readonly Color Door = new(0.35f, 0.2f, 0.1f);

    public static byte[] DrawHouse()
    {
        const int Width = 48;
        const int Height = 44;
        Image image = new(Width, Height);

        for (int y = 2; y < Height - 2; y++)
        {
            for (int x = 2; x < Width - 2; x++)
            {
                bool isRoof = y < 20 && Math.Abs(x - (Width / 2)) <= y + 2;
                bool isDoor = y >= 28 && x is >= 20 and < 28;

                if (isRoof || y >= 20 && x is >= 6 and < 42)
                {
                    image.SetPixel(x, y, isRoof ? Roof : isDoor ? Door : Wall);
                }
            }
        }

        return image.ToPng();
    }
}
