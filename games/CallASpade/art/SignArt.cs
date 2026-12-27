// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>Draws the numbers and signs that lie on the table. The numbers are white, because the game gives them their color.</summary>
internal static class SignArt
{
    private const int Size = 96;
    private const int Columns = 10;
    private const int Rows = 2;
    private const float NumberHeight = 84f;
    private const float PenThickness = 0.17f;

    public static Image Draw()
    {
        Image image = new(Columns * Size, Rows * Size);
        MakeClearWhite(image);

        for (int number = 0; number < 10; number++)
        {
            CreateCanvas(image, number, row: 0).Fill(
                Shapes.Place(Numerals.Create(number, PenThickness), Size / 2f, Size / 2f, NumberHeight), Color.White);
        }

        CreateCanvas(image, column: 0, row: 1).Fill(
            Shapes.Place(Shapes.Line(0.12f, new(-0.17f, 0.46f), new(0.17f, -0.46f)), Size / 2f, Size / 2f, NumberHeight), Color.White);

        Icon[] icons = [Icon.Shovel, Icon.Pick, Icon.Hoe, Icon.Bees];

        for (int index = 0; index < icons.Length; index++)
        {
            icons[index].Draw(CreateCanvas(image, index + 1, row: 1), Size / 2f, Size / 2f, NumberHeight);
        }

        return image;
    }

    /// <summary>Without this, the edges of the white numbers would mix with black when they are drawn smaller.</summary>
    private static void MakeClearWhite(Image image)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                image.SetPixel(x, y, Color.White with { Alpha = 0f });
            }
        }
    }

    private static Canvas CreateCanvas(Image image, int column, int row)
    {
        return new Canvas(image, column * Size, row * Size, Size, Size);
    }
}
