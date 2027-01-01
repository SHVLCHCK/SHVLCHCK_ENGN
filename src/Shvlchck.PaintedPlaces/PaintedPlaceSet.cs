// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>
/// The painted places of a game, from a file in its data. <see cref="PlaceShow"/> goes from one to the next, and <see cref="PlacePainter"/>
/// draws them.
/// </summary>
/// <remarks>The format of the file is <c>schemas/painted-places.schema.json</c>. It never changes while the game runs.</remarks>
public sealed class PaintedPlaceSet
{
    private PaintedPlaceSet(GameData data, PaintedPlacesFile file, IReadOnlyDictionary<string, (int Width, int Height)> sizes)
    {
        Data = data;
        File = file;
        Names = [.. file.Places.Keys];
        Things = (file.Things ?? new Dictionary<string, PaintedThing>()).ToDictionary(
            thing => thing.Key, thing => new ReadyThing(thing.Value, sizes[thing.Value.File]), StringComparer.Ordinal);
    }

    /// <summary>Gets the names of all places, in the order of the file.</summary>
    public IReadOnlyList<string> Names { get; }

    internal GameData Data { get; }

    internal PaintedPlacesFile File { get; }

    internal IReadOnlyDictionary<string, ReadyThing> Things { get; }

    /// <summary>Reads the places, and finds what does not fit together. It also looks at every picture, so that a missing one is found now.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>places.json</c>.</param>
    /// <returns>The places.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file or a picture is missing or has a mistake. The message lists the mistakes with their lines and columns, and says
    /// how to correct them.
    /// </exception>
    public static PaintedPlaceSet Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            PaintedPlacesFile file = data.Read(fileName, PaintedPlacesFile.Format);
            IReadOnlyDictionary<string, (int Width, int Height)> sizes = ReadSizes(data, file);
            (string Path, string Message)[] mistakes = [.. new PaintedPlacesCheck(file, sizes).FindMistakes()];

            if (mistakes.Length == 0)
            {
                return new PaintedPlaceSet(data, file, sizes);
            }

            byte[] bytes = data.ReadBytes(fileName);
            throw new ShvlchckException(
                PaintedPlacesErrorCodes.WrongPlaces,
                string.Join(
                    Environment.NewLine,
                    mistakes.Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(bytes, mistake.Path)}: {mistake.Message}")));
        });
    }

    /// <summary>Finds the place that shows for a name, because some places look different once something happened.</summary>
    /// <param name="name">The name of a place.</param>
    /// <param name="facts">The facts that are set, such as those of a story.</param>
    /// <returns>The name of the first place in <c>instead</c> whose facts are all set, or the same name. Give it to <see cref="PlaceShow.GoTo"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such place. The message lists those that there are.</exception>
    public string FindShown(string name, IReadOnlySet<string> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return GetPlace(name).Instead?.FirstOrDefault(other => other.Needs.All(facts.Contains))?.Place ?? name;
    }

    internal PaintedPlace GetPlace(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return File.Places.TryGetValue(name, out PaintedPlace? place)
            ? place
            : throw new ArgumentException($"There is no place '{name}'. Use one of these: {string.Join(", ", Names)}.", nameof(name));
    }

    private static Dictionary<string, (int Width, int Height)> ReadSizes(GameData data, PaintedPlacesFile file)
    {
        Dictionary<string, (int Width, int Height)> sizes = new(StringComparer.Ordinal);

        foreach (string name in file.Pictures.Values.SelectMany(picture => picture.Layers).Select(layer => layer.Picture)
            .Concat((file.Things?.Values ?? []).Select(thing => thing.File)).Distinct(StringComparer.Ordinal))
        {
            Image image = Image.Load(data, name);
            sizes.Add(name, (image.Width, image.Height));
        }

        return sizes;
    }
}
