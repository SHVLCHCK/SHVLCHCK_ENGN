// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.MapRooms;

/// <summary>
/// Things that are made of simple shapes, such as barrels, lanterns and houses: the contents of a file such as <c>models.json</c>. A
/// <see cref="ModelShelf"/> makes them.
/// </summary>
public sealed record ModelsFile
{
    /// <summary>Gets the format. Read the file with <see cref="Load"/>, which finds more mistakes.</summary>
    public static DataFormat<ModelsFile> Format { get; } = new(
        "models", version: 1, "Things that are made of simple shapes, such as barrels, lanterns and houses.", MapRoomsJson.Default.ModelsFile);

    /// <summary>Gets the color of the dark line around everything.</summary>
    [DataValue("The color of the dark line around everything.")]
    public required Color LineColor { get; init; }

    /// <summary>Gets how wide that line usually is, in tiles.</summary>
    [DataValue("How wide that line usually is, in tiles.", Minimum = 0, Maximum = 0.2)]
    public required float Line { get; init; }

    /// <summary>Gets how many tiles wide and high one picture is.</summary>
    [DataValue("How many tiles wide and high one picture is.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerPicture { get; init; }

    /// <summary>Gets the models, by their names.</summary>
    [DataValue("The models by their names.")]
    public required IReadOnlyDictionary<string, PieceModel> Models { get; init; }

    /// <summary>Reads the file and finds the mistakes that no schema can find.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>models.json</c>.</param>
    /// <returns>The models.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns.
    /// </exception>
    public static ModelsFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            ModelsFile file = data.Read(fileName, Format);
            byte[] contents = data.ReadBytes(fileName);
            string[] mistakes =
            [
                .. file.FindMistakes().Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}"),
            ];

            return mistakes.Length == 0
                ? file
                : throw new ShvlchckException(MapRoomsErrorCodes.WrongModels, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>Lists all pictures of the models, for <see cref="PictureShelf.Prepare"/>.</summary>
    /// <returns>The names of the pictures, each once.</returns>
    public IEnumerable<string> ListPictures()
    {
        return Models.Values.SelectMany(model => model.Pieces).Select(piece => piece.Picture).OfType<string>().Distinct();
    }

    private IEnumerable<(string Path, string Message)> FindMistakes()
    {
        const int Numbers = 3;

        foreach ((string name, PieceModel model) in Models)
        {
            for (int number = 0; number < model.Pieces.Count; number++)
            {
                ModelPiece piece = model.Pieces[number];
                string path = $"models.{name}.pieces[{number}]";

                if (piece.At.Count != Numbers)
                {
                    yield return ($"{path}.at", "This needs 3 numbers: to the right, up, and to the back.");
                }

                if (piece.Size.Count != Numbers)
                {
                    yield return ($"{path}.size", "This needs 3 numbers: the width, the height and the depth.");
                }

                if (piece.Turned is { Count: not Numbers })
                {
                    yield return ($"{path}.turned", "This needs 3 numbers, in degrees: it leans to the back, turns to the left, and leans to the left.");
                }
            }
        }
    }
}
