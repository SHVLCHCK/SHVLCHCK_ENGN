// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Where the pieces are in a picture that has several, or that needs to know where it stands. It has the name of the picture.</summary>
/// <remarks>
/// The format is <c>schemas/picture-pieces.schema.json</c>. Draw them with <see cref="PicturePieces"/>, or name the file in the <c>ground.json</c> of a
/// map.
/// </remarks>
public sealed record PicturePiecesFile
{
    /// <summary>The role of a piece that is the whole picture.</summary>
    public const string Whole = "whole";

    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<PicturePiecesFile> Format { get; } = new(
        "picture-pieces",
        version: 1,
        "Where the pieces of a picture are, each with its role. The library of pictures writes it.",
        PicturePiecesJson.Default.PicturePiecesFile);

    /// <summary>Gets the picture with all pieces.</summary>
    [DataValue("The picture with all pieces.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets how many pixels a tile of a map is wide and high, or null when it does not belong on a map.</summary>
    [DataValue("How many pixels a tile of a map is wide and high. Left out, it does not belong on a map.", Minimum = 4, Maximum = 256)]
    public int? PixelsPerTile { get; init; }

    /// <summary>Gets the pieces by their roles.</summary>
    [DataValue("The pieces by their roles, such as 'shut' and 'open'. The only piece of a picture is 'whole'.")]
    public required IReadOnlyDictionary<string, PicturePiece> Pieces { get; init; }

    /// <summary>Finds a piece.</summary>
    /// <param name="fileName">The name of this file, for the message.</param>
    /// <param name="role">Its role. Without one it is <see cref="Whole"/>, or the only piece there is.</param>
    /// <exception cref="ShvlchckException">Thrown when the picture has no such piece, or several and no role was given.</exception>
    public PicturePiece GetPiece(string fileName, string? role = null)
    {
        if (role is null && Pieces.Count == 1)
        {
            return Pieces.Values.First();
        }

        if (Pieces.TryGetValue(role ?? Whole, out PicturePiece? piece))
        {
            return piece;
        }

        string problem = role is null ? "has several pieces, so say which one" : $"has no piece '{role}'";
        throw new ShvlchckException(
            GraphicsErrorCodes.WrongPiece, $"{fileName} {problem}. It has these: {string.Join(", ", Pieces.Keys)}.");
    }

    /// <summary>Writes the file. Each piece is on one line, so that a person can read it.</summary>
    /// <param name="schema">The path from the file to its schema.</param>
    public string Write(string schema)
    {
        StringBuilder text = new();
        text.Append("{\n");
        text.Append(CultureInfo.InvariantCulture, $"  \"$schema\": \"{schema}\",\n");
        text.Append("  \"formatVersion\": 1,\n");
        text.Append(CultureInfo.InvariantCulture, $"  \"picture\": \"{Picture}\",\n");

        if (PixelsPerTile is int pixels)
        {
            text.Append(CultureInfo.InvariantCulture, $"  \"pixelsPerTile\": {pixels},\n");
        }

        text.Append("  \"pieces\": {\n");
        text.AppendJoin(",\n", Pieces.Select(piece => $"    \"{piece.Key}\": {{ {string.Join(", ", DescribeValues(piece.Value))} }}"));
        return text.Append("\n  }\n}\n").ToString();
    }

    private static IEnumerable<string> DescribeValues(PicturePiece piece)
    {
        (string Name, int? Value)[] numbers =
        [
            ("x", piece.X),
            ("y", piece.Y),
            ("width", piece.Width),
            ("height", piece.Height),
            ("columns", piece.Columns),
            ("rows", piece.Rows),
            ("gap", piece.Gap),
            ("left", piece.Left),
            ("top", piece.Top),
            ("below", piece.Below),
            ("tilesWide", piece.TilesWide),
            ("tilesDeep", piece.TilesDeep),
        ];
        IEnumerable<string> values = numbers
            .Where(number => number.Value is not null)
            .Select(number => string.Create(CultureInfo.InvariantCulture, $"\"{number.Name}\": {number.Value}"));
        return piece.IsFlat is bool isFlat ? values.Append($"\"isFlat\": {(isFlat ? "true" : "false")}") : values;
    }
}

/// <summary>One piece of a picture.</summary>
public sealed record PicturePiece
{
    /// <summary>Gets how far it is from the left side of the picture.</summary>
    [DataValue("The pixels from the left side of the picture.", Minimum = 0)]
    public required int X { get; init; }

    /// <summary>Gets how far it is from the top of the picture.</summary>
    [DataValue("The pixels from the top of the picture.", Minimum = 0)]
    public required int Y { get; init; }

    /// <summary>Gets its width.</summary>
    [DataValue("The width of one version.", Minimum = 1)]
    public required int Width { get; init; }

    /// <summary>Gets its height.</summary>
    [DataValue("The height of one version.", Minimum = 1)]
    public required int Height { get; init; }

    /// <summary>Gets how many versions stand side by side.</summary>
    [DataValue(
        "How many versions stand side by side. In a ground from above they are the inside, the two edges and the two corners. Left out, there is one.",
        Minimum = 1)]
    public int? Columns { get; init; }

    /// <summary>Gets how many versions stand above each other.</summary>
    [DataValue("How many versions stand above each other. In a ground from above they are the pictures of its movement. Left out, there is one.", Minimum = 1)]
    public int? Rows { get; init; }

    /// <summary>Gets how many pixels are between two versions that stand side by side.</summary>
    [DataValue(
        "How many pixels are between two versions that stand side by side. Pictures that are drawn smooth need it, or a little of one shows in the other. Left out, there are none.",
        Minimum = 0)]
    public int? Gap { get; init; }

    /// <summary>Gets how far its left side is from the left side of its tile, seen from the side.</summary>
    [DataValue("Seen from the side: how far its left side is to the right of the left side of its tile.")]
    public int? Left { get; init; }

    /// <summary>Gets how far its upper side is above the lower side of its tile, seen from the side.</summary>
    [DataValue("Seen from the side: how far its upper side is above the lower side of the tile on which it stands or from which it hangs.")]
    public int? Top { get; init; }

    /// <summary>Gets how much of it is below its ground, seen from above.</summary>
    [DataValue("Seen from above: how many pixels of it are below the lower edge of its ground, such as a shadow.", Minimum = 0)]
    public int? Below { get; init; }

    /// <summary>Gets how many tiles it covers from the left to the right, seen from above.</summary>
    [DataValue("Seen from above: how many tiles of ground it covers from the left to the right.", Minimum = 1)]
    public int? TilesWide { get; init; }

    /// <summary>Gets how many tiles it covers from the front to the back, seen from above.</summary>
    [DataValue("Seen from above: how many tiles of ground it covers from the front to the back.", Minimum = 1)]
    public int? TilesDeep { get; init; }

    /// <summary>Gets whether it lies flat on the ground, seen from above.</summary>
    [DataValue("Seen from above: whether it lies flat on the ground, so that nobody is behind it.")]
    public bool? IsFlat { get; init; }
}
