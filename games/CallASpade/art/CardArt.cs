// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Art;

/// <summary>
/// Draws all cards into one picture. They are plain for now, with a large number and the shape of their tool. Only the 4 of the shovel
/// is real pixel art, to see how that looks on the tilted table.
/// </summary>
internal static class CardArt
{
    /// <summary>
    /// The width of a card in pixels. Each of its 56 pixels of art is 4 by 4 here, because a card in the hand is about 113 pixels wide in a
    /// window of 1280 by 720, 170 at 1920 by 1080 and 226 at 2560 by 1440. A pixel of the art is then 2, 3 or 4 pixels of the window.
    /// </summary>
    public const int Width = 224;
    public const int Height = 308;

    /// <summary>The plain cards are described in smaller units, 128 for the width.</summary>
    private const int PlainWidth = 128;
    private const int PlainHeight = 176;
    private const int Columns = 8;
    private const int Rows = 4;
    private const int HighestNumber = 6;
    private const float Middle = PlainWidth / 2f;

    public static Image Draw()
    {
        Image image = new(Columns * Width, Rows * Height);

        // The engine draws a picture without clear pixels as something solid, which throws shadows.
        new Canvas(image, 0, 0, image.Width, image.Height).Fill(_ => -1f, Palette.Paper);

        for (int number = 1; number <= HighestNumber; number++)
        {
            DrawDigging(CreateCanvas(image, number - 1, row: 0), number, Palette.Shovel, Icon.Shovel);
            DrawDigging(CreateCanvas(image, number - 1, row: 1), number, Palette.Pick, Icon.Pick);
            DrawDigging(CreateCanvas(image, number - 1, row: 2), number, Palette.Hoe, Icon.Hoe);
        }

        PixelArtCard.Draw(CreateCanvas(image, PixelArtCard.Number - 1, row: 0));
        DrawSpecial(CreateCanvas(image, column: 6, row: 0), Icon.Heap);
        DrawSpecial(CreateCanvas(image, column: 7, row: 0), Icon.HoneyCake);
        DrawSpecial(CreateCanvas(image, column: 6, row: 1), Icon.Bees);
        DrawSpecial(CreateCanvas(image, column: 7, row: 1), Icon.Hammer);
        DrawSpecial(CreateCanvas(image, column: 6, row: 2), Icon.Spectacles);
        DrawSpecial(CreateCanvas(image, column: 7, row: 2), Icon.Claw);
        DrawTreasure(CreateCanvas(image, column: 0, row: 3));
        DrawBack(CreateCanvas(image, column: 1, row: 3));
        return image;
    }

    private static Canvas CreateCanvas(Image image, int column, int row)
    {
        return new Canvas(image, column * Width, row * Height, Width, Height, (float)Width / PlainWidth);
    }

    private static void DrawPaper(Canvas canvas, Color frame)
    {
        canvas.Fill(Shapes.Box(-1f, -1f, PlainWidth + 2f, PlainHeight + 2f), Palette.Paper);
        canvas.Fill(Shapes.Outline(Shapes.Box(8f, 8f, PlainWidth - 16f, PlainHeight - 16f, 8f), 4f), frame);
    }

    private static void DrawDigging(Canvas canvas, int number, Color color, Icon tool)
    {
        DrawPaper(canvas, color);
        canvas.Fill(Shapes.Place(Numerals.Create(number, thickness: 0.19f), Middle, 62f, 84f), color);
        tool.Draw(canvas, Middle, 134f, 54f);
    }

    /// <summary>A special card has a band above and below, so that one sees at once that it has no tool.</summary>
    private static void DrawSpecial(Canvas canvas, Icon icon)
    {
        DrawPaper(canvas, Palette.Special);
        canvas.Fill(Shapes.Box(8f, 8f, PlainWidth - 16f, 18f, 6f), Palette.Special);
        canvas.Fill(Shapes.Box(8f, PlainHeight - 26f, PlainWidth - 16f, 18f, 6f), Palette.Special);
        icon.Draw(canvas, Middle, PlainHeight / 2f, 92f);
    }

    /// <summary>The game puts the depth in the middle and the honey beside the drop, because both can change.</summary>
    private static void DrawTreasure(Canvas canvas)
    {
        canvas.Fill(Shapes.Box(-1f, -1f, PlainWidth + 2f, PlainHeight + 2f), Palette.PaperShade);
        canvas.Fill(Shapes.Outline(Shapes.Box(7f, 7f, PlainWidth - 14f, PlainHeight - 14f, 8f), 5f), Palette.HoneyShade);
        Icon.HoneyDrop.Draw(canvas, 44f, 140f, 40f);
    }

    private static void DrawBack(Canvas canvas)
    {
        DrawPaper(canvas, Palette.Back);
        canvas.Fill(Shapes.Box(14f, 14f, PlainWidth - 28f, PlainHeight - 28f, 5f), Palette.Back);

        for (int row = 0; row < 7; row++)
        {
            for (int column = 0; column < 5; column++)
            {
                float x = Middle + ((column - 2) * 20f) + (row % 2 == 0 ? 0f : 10f);

                if (x < PlainWidth - 20f)
                {
                    canvas.Fill(Shapes.Ellipse(x, 88f + ((row - 3) * 20f), 4f, 6f), Palette.BackLight);
                }
            }
        }
    }
}
