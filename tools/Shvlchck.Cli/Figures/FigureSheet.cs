// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;

namespace Shvlchck.Cli.Figures;

/// <summary>All pieces of a figure from all sides on one picture, and the file that tells the game where they are.</summary>
/// <param name="Picture">The picture.</param>
/// <param name="Figure">The contents of the file.</param>
internal sealed record FigureSheet(Image Picture, JointedFigureFile Figure)
{
    private const int NumbersOfAPlace = 3;
    private const int Width = 512;

    /// <summary>The game keeps smaller copies of the picture, the smallest with an eighth of its size. A piece that begins at such a place never mixes with another.</summary>
    private const int Step = 8;

    private static readonly float[] SidesOfAnEvenPicture = [0f, 45f, 90f, 135f, 180f];
    private static readonly float[] SidesOfAnUnevenPicture = [0f, 45f, 90f, 135f, 180f, -135f, -90f, -45f];

    /// <summary>Draws a figure.</summary>
    /// <param name="file">What the figure is made of.</param>
    /// <param name="source">Its file, for messages.</param>
    /// <param name="sourceName">The name of its file.</param>
    /// <param name="pictureName">The name of the picture in the data folder.</param>
    /// <exception cref="ShvlchckException">Thrown when the figure has a mistake.</exception>
    public static FigureSheet Draw(BlockFigureFile file, FigureSource source, string sourceName, string pictureName)
    {
        Dictionary<string, JointedPartPicture> pictures = [];
        List<(DrawnPiece Piece, float[] Area)> pieces = [];

        foreach ((string name, BlockPicture picture) in file.Pictures)
        {
            JointPlace hangs = JointedPictures.FindHangingPlace(file.Build, name, sourceName);
            BoxInSpace[] boxes = ReadBoxes(name, picture, source);
            Vector3 lowest = boxes.Select(box => box.Middle - box.Half).Aggregate(Vector3.Min);
            Vector3 highest = boxes.Select(box => box.Middle + box.Half).Aggregate(Vector3.Max);
            Vector3 middle = Vector3.Transform(((lowest + highest) / 2f) - hangs.Place, Quaternion.Conjugate(hangs.Turn));
            BoxInSpace[] seenFromThere = [.. boxes.Select(box => box with { Middle = box.Middle - hangs.Place })];
            IReadOnlyList<float> around = picture.Around ?? (picture.IsUneven == true ? SidesOfAnUnevenPicture : SidesOfAnEvenPicture);
            pictures.Add(name, new JointedPartPicture
            {
                Middle = [MathF.Round(middle.X, 2), MathF.Round(middle.Y, 2), MathF.Round(middle.Z, 2)],
                IsUneven = picture.IsUneven,
                Sides = [.. around.Select(side => DrawSide(new BlockPainter(file, seenFromThere, hangs, side, file.DegreesFromAbove), side))],
            });
        }

        return new FigureSheet(
            Lay(pieces, file.LineColor with { Alpha = 0f }),
            new JointedFigureFile
            {
                Picture = pictureName,
                PixelsPerUnit = file.PixelsPerUnit,
                Height = file.Height,
                DegreesFromAbove = file.DegreesFromAbove,
                Build = file.Build,
                Pictures = pictures,
            });

        JointedPartSide DrawSide(BlockPainter painter, float around)
        {
            (DrawnPiece inside, DrawnPiece line) = painter.Draw();
            return new JointedPartSide { From = [around, file.DegreesFromAbove], Inside = Add(inside), Line = Add(line) };
        }

        // The numbers come when every piece has its place.
        float[] Add(DrawnPiece piece)
        {
            float[] area = new float[6];
            pieces.Add((piece, area));
            return area;
        }
    }

    /// <summary>Writes the file for the game, with each list of numbers on one line.</summary>
    /// <param name="schema">The path from the file to its schema, or null.</param>
    public string Describe(string? schema)
    {
        JsonObject contents = JsonSerializer.SerializeToNode(Figure, JointedFiguresJson.Default.JointedFigureFile)!.AsObject();
        contents.Insert(0, "formatVersion", 1);

        if (schema is not null)
        {
            contents.Insert(0, "$schema", schema);
        }

        StringBuilder text = new();
        Write(contents, text, indent: "");
        return text.Append('\n').ToString();
    }

    private static BoxInSpace[] ReadBoxes(string name, BlockPicture picture, FigureSource source)
    {
        string path = FigureSource.GetPath("pictures", name);

        if (picture.Blocks.Count == 0)
        {
            throw source.DescribeMistake(path, $"The picture '{name}' has no blocks.");
        }

        return
        [
            .. picture.Blocks.Select((block, number) => new BoxInSpace(
                source.ReadPlace(block.At, $"{path}.blocks[{number}].at"),
                block.Size.Count == NumbersOfAPlace
                    ? new Vector3(block.Size[0], block.Size[1], block.Size[2]) / 2f
                    : throw source.DescribeMistake(
                        $"{path}.blocks[{number}].size", $"This needs 3 numbers, the length, the height and the width, but it has {block.Size.Count}."),
                block.Color)),
        ];
    }

    /// <summary>Puts the pieces beside each other in rows, the highest first, and writes down where each one is.</summary>
    private static Image Lay(List<(DrawnPiece Piece, float[] Area)> pieces, Color nothing)
    {
        int width = Math.Max(Width, pieces.Max(entry => RoundUp(entry.Piece.Image.Width)));
        (int x, int y, int rowHeight) = (0, 0, 0);

        foreach ((DrawnPiece piece, float[] area) in pieces.OrderByDescending(entry => entry.Piece.Image.Height))
        {
            if (x + piece.Image.Width > width)
            {
                (x, y, rowHeight) = (0, y + rowHeight, 0);
            }

            float[] numbers = [x, y, piece.Image.Width, piece.Image.Height, MathF.Round(piece.Hangs.X, 2), MathF.Round(piece.Hangs.Y, 2)];
            numbers.CopyTo(area, 0);
            x += RoundUp(piece.Image.Width);
            rowHeight = Math.Max(rowHeight, RoundUp(piece.Image.Height));
        }

        Image sheet = new(width, y + rowHeight);

        for (int pixel = 0; pixel < sheet.Width * sheet.Height; pixel++)
        {
            sheet.SetPixel(pixel % sheet.Width, pixel / sheet.Width, nothing);
        }

        foreach ((DrawnPiece piece, float[] area) in pieces)
        {
            for (int pixel = 0; pixel < piece.Image.Width * piece.Image.Height; pixel++)
            {
                (int left, int top) = (pixel % piece.Image.Width, pixel / piece.Image.Width);
                sheet.SetPixel((int)area[0] + left, (int)area[1] + top, piece.Image.GetPixel(left, top));
            }
        }

        return sheet;
    }

    /// <summary>One more pixel always stays free, so that a piece never touches the next one.</summary>
    private static int RoundUp(int size)
    {
        return ((size / Step) + 1) * Step;
    }

    private static void Write(JsonNode node, StringBuilder text, string indent)
    {
        (char open, char close, (string Before, JsonNode Value)[] values) = node switch
        {
            JsonObject group => ('{', '}', group.Where(pair => pair.Value is not null).Select(pair => ($"\"{pair.Key}\": ", pair.Value!)).ToArray()),
            JsonArray list => ('[', ']', list.Select(value => ("", value!)).ToArray()),
            _ => (' ', ' ', []),
        };

        if (node is JsonValue || values.All(value => value.Value is JsonValue && node is JsonArray))
        {
            text.Append(node is JsonArray ? $"[{string.Join(", ", values.Select(value => value.Value.ToJsonString()))}]" : node.ToJsonString());
            return;
        }

        string inner = indent + "  ";
        text.Append(open);

        for (int index = 0; index < values.Length; index++)
        {
            text.Append(CultureInfo.InvariantCulture, $"{(index == 0 ? "" : ",")}\n{inner}{values[index].Before}");
            Write(values[index].Value, text, inner);
        }

        text.Append(CultureInfo.InvariantCulture, $"\n{indent}{close}");
    }
}
