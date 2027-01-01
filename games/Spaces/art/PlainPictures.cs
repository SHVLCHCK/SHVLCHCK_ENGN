// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.Art;

/// <summary>
/// Draws the few pictures that the spaces need from squares of one color. They only show where a picture belongs, and a game replaces them by its
/// own.
/// </summary>
internal static class PlainPictures
{
    private const string FileName = "pictures.json";
    private const char Nothing = '.';

    /// <summary>Draws all pictures.</summary>
    /// <param name="gameFolder">The folder of the game.</param>
    /// <returns>The pictures by the names of their files in the data folder.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file with the squares has a mistake.</exception>
    public static IReadOnlyDictionary<string, Image> Draw(string gameFolder)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(gameFolder, "art"));
        PicturesFile file = data.Read(FileName, PicturesFile.Format);
        return file.Pictures.ToDictionary(picture => picture.Key, picture => Draw(picture.Key, picture.Value, file.Colors));
    }

    private static Image Draw(string name, SquarePicture picture, IReadOnlyDictionary<string, Color> colors)
    {
        int columns = picture.Rows[0].Length;

        if (picture.Rows.Any(row => row.Length != columns || row.Any(square => square != Nothing && !colors.ContainsKey(square.ToString()))))
        {
            throw new ShvlchckException("SPACES2", $"{FileName}: Every row of '{name}' needs {columns} characters, each a dot or one of 'colors'.");
        }

        int size = picture.PixelsPerSquare;
        Image image = new(columns * size, picture.Rows.Count * size);

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                char square = picture.Rows[y / size][x / size];
                image.SetPixel(x, y, square == Nothing ? Color.Black with { Alpha = 0f } : colors[square.ToString()]);
            }
        }

        return image;
    }
}

/// <summary>The contents of <c>art/pictures.json</c>.</summary>
internal sealed record PicturesFile
{
    public static DataFormat<PicturesFile> Format { get; } = new(
        "plain-pictures", version: 1, "Plain pictures that are made of squares.", PicturesJson.Default.PicturesFile);

    [DataValue("The colors, each with a single character as its name.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    [DataValue("The pictures, by the names of their files in the data folder of the game.")]
    public required IReadOnlyDictionary<string, SquarePicture> Pictures { get; init; }
}

/// <summary>A picture that is made of squares.</summary>
internal sealed record SquarePicture
{
    [DataValue("How many pixels each square is wide and high.", Minimum = 1, Maximum = 256)]
    public required int PixelsPerSquare { get; init; }

    [DataValue("The rows from top to bottom. Each character is a square, and a dot is nothing.")]
    public required IReadOnlyList<string> Rows { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PicturesFile))]
internal sealed partial class PicturesJson : JsonSerializerContext;
