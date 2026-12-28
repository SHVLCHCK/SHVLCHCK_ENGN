// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Figures;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Draws a small person in parts, with code and without any file: a body, a head, eyes that blink and a mouth.</summary>
internal static class MarketPerson
{
    private const int HeadRow = 36;
    private const int EyesRow = 58;
    private const int MouthsRow = 62;

    private static readonly Color Skin = new(0.87f, 0.67f, 0.5f);
    private static readonly Color Dark = new(0.15f, 0.1f, 0.12f);

    /// <summary>Says which part of the picture shows what, and what moves together.</summary>
    public static FigureFile Figure { get; } = new()
    {
        Picture = "drawn-by-code.png",
        HipsY = 10,
        ShouldersY = 34,
        NeckY = 36,
        HeadHeight = 22,
        EyesY = 48,
        Values =
        [
            new FigureRange { Value = FigureValue.HeadTurn, From = -1f, To = 1f, Count = 3 },
            new FigureRange { Value = FigureValue.Lids, From = 0f, To = 1f, Count = 2 },
            new FigureRange { Value = FigureValue.MouthCurve, From = -1f, To = 1f, Count = 3 },
            new FigureRange { Value = FigureValue.MouthOpen, From = 0f, To = 1f, Count = 2 },
        ],
        Parts =
        [
            CreatePart("body", FigureAnchor.Body, new FigureCell { Width = 24, Height = 36, Columns = 1, FirstRow = 0 }, top: 36, [-12, -12, -12]),
            CreatePart("head", FigureAnchor.Head, new FigureCell { Width = 20, Height = 22, Columns = 1, FirstRow = HeadRow }, top: 58, [-10, -10, -10]),
            CreatePart(
                "eyes",
                FigureAnchor.Face,
                new FigureCell { Width = 10, Height = 4, Columns = 2, FirstRow = EyesRow },
                top: 50,
                [-8, -5, -2],
                pictures: 2,
                FigureValue.Lids),
            CreatePart(
                "mouth",
                FigureAnchor.Face,
                new FigureCell { Width = 8, Height = 5, Columns = 6, FirstRow = MouthsRow },
                top: 44,
                [-7, -4, -1],
                pictures: 6,
                FigureValue.MouthCurve,
                FigureValue.MouthOpen),
        ],
    };

    /// <summary>Draws all parts beside and below each other. The rows go down here, as in every picture.</summary>
    public static Image Draw(Color clothes, Color hair)
    {
        Image picture = new(48, MouthsRow + 5);
        Fill(picture, 0, 0, 24, 36, clothes);
        Fill(picture, 0, HeadRow, 20, 22, Skin);
        Fill(picture, 0, HeadRow, 20, 6, hair);

        // The eyes are closed in the first picture and open in the second.
        Fill(picture, 0, EyesRow + 2, 3, 1, Dark);
        Fill(picture, 7, EyesRow + 2, 3, 1, Dark);
        Fill(picture, 10, EyesRow, 3, 4, Dark);
        Fill(picture, 17, EyesRow, 3, 4, Dark);

        // Three mouths, sad, straight and glad, and each of them closed and open.
        for (int curve = 0; curve < 3; curve++)
        {
            for (int open = 0; open < 2; open++)
            {
                int left = ((curve * 2) + open) * 8;
                int corners = MouthsRow + 2 - curve + 1;
                Fill(picture, left + 1, MouthsRow + 2, 6, 1 + (open * 2), Dark);
                Fill(picture, left, corners, 1, 1, Dark);
                Fill(picture, left + 7, corners, 1, 1, Dark);
            }
        }

        return picture;
    }

    /// <summary>Makes a part that goes aside with the head. The numbers after it choose one of its pictures.</summary>
    private static FigurePart CreatePart(
        string name, FigureAnchor follows, FigureCell cell, int top, int[] lefts, int pictures = 1, params FigureValue[] values)
    {
        return new FigurePart
        {
            Name = name,
            Follows = follows,
            Cell = cell,
            Top = top,
            Lefts = lefts,
            Values = [FigureValue.HeadTurn, .. values],

            // The same pictures for each of the three turns of the head.
            Cells = [.. lefts.SelectMany(_ => Enumerable.Range(0, pictures))],
        };
    }

    private static void Fill(Image picture, int left, int top, int width, int height, Color color)
    {
        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++)
            {
                picture.SetPixel(x, y, color);
            }
        }
    }
}
