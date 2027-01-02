// 270102_code
// 270102_documentation
namespace Shvlchck.Graphics.Fonts;

/// <summary>Puts shapes with their edge distances side by side on one picture, such as the letters of a font.</summary>
/// <param name="width">How wide the picture is.</param>
/// <param name="reach">How many pixels around each shape know their distance from its edge.</param>
internal sealed class SharpPicture(int width, int reach)
{
    private readonly List<(PixelRegion Region, byte[] Distances)> shapes = [];
    private int nextX;
    private int rowTop;
    private int rowHeight;

    /// <summary>Finds a width for shapes of this size, so that the picture is about square.</summary>
    public static int ChooseWidth(long area, int widest)
    {
        return Math.Max(widest, (int)MathF.Ceiling(MathF.Sqrt(area) * 1.1f));
    }

    /// <summary>Adds a shape with room around it.</summary>
    /// <param name="coverage">How much of each pixel the shape covers, row by row.</param>
    /// <param name="shapeWidth">How many pixels are in a row of the shape.</param>
    /// <param name="shapeHeight">How many rows it has.</param>
    /// <returns>Where it is on the picture, with the room around it.</returns>
    public PixelRegion Add(ReadOnlySpan<byte> coverage, int shapeWidth, int shapeHeight)
    {
        int wholeWidth = shapeWidth + (2 * reach);
        int wholeHeight = shapeHeight + (2 * reach);
        byte[] withRoom = new byte[wholeWidth * wholeHeight];

        for (int row = 0; row < shapeHeight; row++)
        {
            coverage.Slice(row * shapeWidth, shapeWidth).CopyTo(withRoom.AsSpan(((row + reach) * wholeWidth) + reach));
        }

        if (nextX + wholeWidth > width)
        {
            rowTop += rowHeight;
            nextX = 0;
            rowHeight = 0;
        }

        PixelRegion region = new(nextX, rowTop, wholeWidth, wholeHeight);
        shapes.Add((region, EdgeDistances.Find(withRoom, wholeWidth, wholeHeight, reach)));
        nextX += wholeWidth;
        rowHeight = Math.Max(rowHeight, wholeHeight);
        return region;
    }

    /// <summary>Gives the finished picture. Its alpha has the distances, and it has no other colors.</summary>
    public Image CreateImage()
    {
        Image image = new(width, Math.Max(1, rowTop + rowHeight));
        Span<byte> pixels = image.Pixels;

        foreach ((PixelRegion region, byte[] distances) in shapes)
        {
            for (int row = 0; row < region.Height; row++)
            {
                for (int column = 0; column < region.Width; column++)
                {
                    int place = (((region.Y + row) * width) + region.X + column) * Image.BytesPerPixel;
                    pixels[place + Image.BytesPerPixel - 1] = distances[(row * region.Width) + column];
                }
            }
        }

        return image;
    }
}
