// 261230_code
// 261230_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Art.Cartoon;

/// <summary>All sides of a figure beside each other in one picture, and where each of them is.</summary>
/// <param name="Picture">The picture.</param>
/// <param name="CellWidth">How wide the place of each side is.</param>
/// <param name="CellHeight">How high it is.</param>
/// <param name="FeetX">Where the figure stands in each place, in pixels from its left.</param>
/// <param name="FeetY">The same from its top.</param>
/// <param name="FigureHeight">How many pixels it is from the ground to the top of the figure, seen from the front.</param>
/// <param name="Sides">The sides from left to right.</param>
internal sealed record CartoonSheet(
    Image Picture, int CellWidth, int CellHeight, int FeetX, int FeetY, int FigureHeight, IReadOnlyList<CartoonSide> Sides)
{
    /// <summary>Places of this size can be halved four times, so that the smaller copies on the graphics card do not mix neighbors.</summary>
    private const int CellStep = 16;

    /// <summary>The smallest copies mix this many pixels, so that much stays empty at the edges.</summary>
    private const int EmptyEdge = 4;

    /// <summary>Draws a figure from all sides of its file.</summary>
    public static CartoonSheet Draw(CartoonFigure figure)
    {
        IReadOnlyList<CartoonSide> sides = figure.File.Sides;
        CartoonPicture[] pictures = [.. sides.AsParallel().AsOrdered().Select(side => new CartoonPainter(figure, side.Degrees).Draw())];

        // The middle of the feet is in the middle of each place, because the game mirrors some of them.
        int toSide = pictures.Max(picture => Math.Max(picture.FeetX, picture.Image.Width - picture.FeetX)) + EmptyEdge;
        int above = pictures.Max(picture => picture.FeetY) + EmptyEdge;
        int below = pictures.Max(picture => picture.Image.Height - picture.FeetY) + EmptyEdge;
        int width = RoundUp(2 * toSide);
        int height = RoundUp(above + below);
        Image sheet = new(width * pictures.Length, height);
        Clear(sheet, figure.File.Lines.Color with { Alpha = 0f });

        for (int index = 0; index < pictures.Length; index++)
        {
            CartoonPicture picture = pictures[index];
            Copy(picture.Image, sheet, (index * width) + (width / 2) - picture.FeetX, above - picture.FeetY);
        }

        return new CartoonSheet(sheet, width, height, width / 2, above, pictures[0].FeetY, sides);
    }

    /// <summary>Writes the file that tells the game where everything is.</summary>
    /// <param name="pictureName">The name of the picture in the data folder.</param>
    /// <param name="schema">The path from the file to its schema.</param>
    public string Describe(string pictureName, string schema)
    {
        string sides = string.Join(", ", Sides.Select(side => side.Degrees.ToString(CultureInfo.InvariantCulture)));

        return $$"""
            {
              "$schema": "{{schema}}",
              "formatVersion": 1,
              "picture": "{{pictureName}}",
              "cellWidth": {{CellWidth}},
              "cellHeight": {{CellHeight}},
              "feetX": {{FeetX}},
              "feetY": {{FeetY}},
              "figureHeight": {{FigureHeight}},
              "sides": [{{sides}}]
            }

            """.ReplaceLineEndings("\n");
    }

    private static int RoundUp(int size)
    {
        return (size + CellStep - 1) / CellStep * CellStep;
    }

    private static void Clear(Image image, Color color)
    {
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                image.SetPixel(x, y, color);
            }
        }
    }

    private static void Copy(Image from, Image to, int left, int top)
    {
        for (int y = 0; y < from.Height; y++)
        {
            for (int x = 0; x < from.Width; x++)
            {
                to.SetPixel(left + x, top + y, from.GetPixel(x, y));
            }
        }
    }
}
