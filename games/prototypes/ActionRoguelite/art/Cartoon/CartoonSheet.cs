// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Art.Cartoon;

/// <summary>All pieces of a figure from all their sides in one picture, and the file that tells the game where everything is.</summary>
/// <param name="Picture">The picture.</param>
/// <param name="Figure">The contents of the file.</param>
internal sealed record CartoonSheet(Image Picture, FigureFile Figure)
{
    /// <summary>The smallest copy on the graphics card mixes this many pixels, so each piece begins at such a place and never mixes with a neighbor.</summary>
    private const int Step = 8;

    /// <summary>So much stays empty around each piece, for its soft edge.</summary>
    private const int EmptyEdge = 2;

    private const int WidestSheet = 1024;

    /// <summary>Two pictures count as the same when their pixels differ by less than this on average. Nobody sees that.</summary>
    private const float MostDifference = 0.01f;

    /// <summary>How many smaller copies of the picture the graphics card keeps. The game asks for as many.</summary>
    private const int SmallerCopies = 3;

    private const int BytesOfAPixel = 4;

    /// <summary>The dark shapes have only one color, and most of them lies behind the figure. At half the size they need a quarter of the memory.</summary>
    private const int DarkShapesSmaller = 2;

    /// <summary>How many bytes the picture needs on the graphics card, with its smaller copies.</summary>
    public int BytesOnTheCard => CountBytesOnTheCard(Picture);

    /// <summary>Counts how many bytes a picture needs on the graphics card, with its smaller copies.</summary>
    public static int CountBytesOnTheCard(Image picture)
    {
        return Enumerable.Range(0, SmallerCopies + 1).Sum(copy => (picture.Width >> copy) * (picture.Height >> copy) * BytesOfAPixel);
    }

    /// <summary>Draws a figure.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="pictureName">The name that the picture gets in the data folder.</param>
    public static CartoonSheet Draw(CartoonFigure figure, string pictureName)
    {
        CartoonFigureFile file = figure.File;
        Drawing[] drawings =
        [
            .. figure.Pieces
                .SelectMany(piece => piece.Value.Entry.Above.SelectMany(above => piece.Value.Entry.Around.Select(around => (piece.Key, piece.Value, around, above))))
                .AsParallel().AsOrdered()
                .Select(side => Draw(file, side.Key, side.Value, side.around, side.above)),
        ];
        Dictionary<CartoonPicture, CartoonPicture> same = FindSame([.. drawings.SelectMany(drawing => new[] { drawing.Inside, drawing.Line })]);
        (Image sheet, IReadOnlyDictionary<CartoonPicture, IReadOnlyList<float>> areas) = Lay([.. same.Values.Distinct()], file.Lines.Color with { Alpha = 0f });

        return new CartoonSheet(
            sheet,
            new FigureFile
            {
                Picture = pictureName,
                PixelsPerUnit = file.PixelsPerUnit,
                DarkShapesSmaller = DarkShapesSmaller,
                Height = file.Height,
                DegreesFromAbove = file.DegreesFromAbove,
                Build = file.Build,
                Pictures = figure.Pieces.ToDictionary(
                    piece => piece.Key,
                    piece => new PartPicture
                    {
                        Middle = FindMiddle(piece.Value),
                        IsUneven = piece.Value.Entry.IsUneven,
                        Sides =
                        [
                            .. drawings.Where(drawing => drawing.Name == piece.Key).Select(drawing => new PartSide
                            {
                                From = [drawing.Around, drawing.Above],
                                Inside = areas[same[drawing.Inside]],
                                Line = areas[same[drawing.Line]],
                            }),
                        ],
                    }),
            });
    }

    /// <summary>Writes the file for the game. Each list of numbers is on one line, so that a person can read it.</summary>
    /// <param name="schema">The path from the file to its schema.</param>
    public string Describe(string schema)
    {
        JsonObject contents = JsonSerializer.SerializeToNode(Figure, GameJson.Default.FigureFile)!.AsObject();
        contents.Insert(0, "$schema", schema);
        contents.Insert(1, "formatVersion", 1);
        StringBuilder text = new();
        Write(contents, text, 0);
        return text.Append('\n').ToString();
    }

    private static Drawing Draw(CartoonFigureFile file, string name, CartoonPiece piece, float around, float above)
    {
        (CartoonPicture inside, CartoonPicture line) = new CartoonPainter(file, piece, around, above).Draw();
        return new Drawing(name, around, above, inside, line.Shrink(DarkShapesSmaller));
    }

    /// <summary>Finds the middle of a piece as the game needs it, seen from the joint or bone on which it hangs.</summary>
    private static float[] FindMiddle(CartoonPiece piece)
    {
        Vector3 middle = Vector3.Transform(piece.Bounds.Center - piece.Hangs.Place, Quaternion.Conjugate(piece.Hangs.Turn));
        return [MathF.Round(middle.X, 1), MathF.Round(middle.Y, 1), MathF.Round(middle.Z, 1)];
    }

    /// <summary>
    /// Finds pictures that look the same, such as a round stick from all sides around it, and the dark shapes of many things. Only one of them is saved.
    /// </summary>
    private static Dictionary<CartoonPicture, CartoonPicture> FindSame(CartoonPicture[] pictures)
    {
        Dictionary<CartoonPicture, CartoonPicture> same = new(ReferenceEqualityComparer.Instance);
        List<CartoonPicture> kept = [];

        foreach (CartoonPicture picture in pictures)
        {
            CartoonPicture? found = kept.Find(other => LooksLike(picture, other));

            if (found is null)
            {
                kept.Add(picture);
            }

            same.Add(picture, found ?? picture);
        }

        return same;
    }

    private static bool LooksLike(CartoonPicture first, CartoonPicture second)
    {
        Image image = first.Image;

        if ((image.Width, image.Height, first.HangsX, first.HangsY) != (second.Image.Width, second.Image.Height, second.HangsX, second.HangsY))
        {
            return false;
        }

        float difference = 0f;

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                difference += Compare(image.GetPixel(x, y), second.Image.GetPixel(x, y));
            }
        }

        return difference < MostDifference * image.Width * image.Height;
    }

    /// <summary>Gives how much two pixels differ. What is see-through counts less.</summary>
    private static float Compare(Color first, Color second)
    {
        Vector4 one = new(new Vector3(first.Red, first.Green, first.Blue) * first.Alpha, first.Alpha);
        Vector4 other = new(new Vector3(second.Red, second.Green, second.Blue) * second.Alpha, second.Alpha);
        return Vector4.Distance(one, other);
    }

    /// <summary>Lays the pictures in rows, the highest first, so that little stays empty.</summary>
    private static (Image Sheet, IReadOnlyDictionary<CartoonPicture, IReadOnlyList<float>> Areas) Lay(CartoonPicture[] pictures, Color nothing)
    {
        Dictionary<CartoonPicture, (int Left, int Top)> places = new(ReferenceEqualityComparer.Instance);
        int left = 0;
        int top = 0;
        int rowHeight = 0;
        int width = Math.Max(WidestSheet, pictures.Max(picture => GetRoom(picture.Image.Width)));

        foreach (CartoonPicture picture in pictures.OrderByDescending(picture => picture.Image.Height))
        {
            if (left + GetRoom(picture.Image.Width) > width)
            {
                (left, top, rowHeight) = (0, top + rowHeight, 0);
            }

            places.Add(picture, (left, top));
            left += GetRoom(picture.Image.Width);
            rowHeight = Math.Max(rowHeight, GetRoom(picture.Image.Height));
        }

        Image sheet = CreateEmpty(width, top + rowHeight, nothing);
        Dictionary<CartoonPicture, IReadOnlyList<float>> areas = new(ReferenceEqualityComparer.Instance);

        foreach ((CartoonPicture picture, (int x, int y)) in places)
        {
            Copy(picture.Image, sheet, x + EmptyEdge, y + EmptyEdge);
            areas.Add(
                picture,
                [
                    x, y, picture.Image.Width + (2 * EmptyEdge), picture.Image.Height + (2 * EmptyEdge),
                    picture.HangsX + EmptyEdge, picture.HangsY + EmptyEdge,
                ]);
        }

        return (sheet, areas);
    }

    private static int GetRoom(int size)
    {
        return (size + (2 * EmptyEdge) + Step - 1) / Step * Step;
    }

    private static Image CreateEmpty(int width, int height, Color color)
    {
        Image image = new(width, height);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                image.SetPixel(x, y, color);
            }
        }

        return image;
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

    private static void Write(JsonNode node, StringBuilder text, int depth)
    {
        string inner = new(' ', (depth + 1) * 2);
        string outer = new(' ', depth * 2);

        switch (node)
        {
            case JsonObject group:
                WriteList([.. group.Where(pair => pair.Value is not null)], '{', '}', pair =>
                {
                    text.Append(CultureInfo.InvariantCulture, $"\"{pair.Key}\": ");
                    Write(pair.Value!, text, depth + 1);
                });
                break;

            case JsonArray list when list.All(value => value is JsonValue):
                text.Append('[').AppendJoin(", ", list.Select(value => value!.ToJsonString())).Append(']');
                break;

            case JsonArray list:
                WriteList([.. list], '[', ']', value => Write(value!, text, depth + 1));
                break;

            default:
                text.Append(node.ToJsonString());
                break;
        }

        void WriteList<T>(T[] values, char start, char end, Action<T> write)
        {
            text.Append(start).Append('\n');

            for (int index = 0; index < values.Length; index++)
            {
                text.Append(inner);
                write(values[index]);
                text.Append(index < values.Length - 1 ? ",\n" : "\n");
            }

            text.Append(outer).Append(end);
        }
    }

    private sealed record Drawing(string Name, float Around, float Above, CartoonPicture Inside, CartoonPicture Line);
}
