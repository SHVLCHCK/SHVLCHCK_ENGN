// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies;

/// <summary>Who comes when and from where, wave after wave.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>waves.json</c>. The format is <c>schemas/waves.schema.json</c>. The kinds of enemies are
/// those of <c>enemies.json</c>. <see cref="EnemyWaves"/> plays it.
/// </remarks>
public sealed record WavesFile
{
    /// <summary>Gets how far away from the hero everybody appears.</summary>
    [DataValue(
        "How far away from the hero everybody appears at least, in tiles, so that nobody comes out of nowhere right beside her.",
        Minimum = 0,
        Maximum = 1000)]
    public required float TilesFromHero { get; init; }

    /// <summary>Gets how easy or hard the waves can be, or null for only one way.</summary>
    [DataValue(
        "How easy or hard the waves can be, by names of your own, such as 'easy' and 'hard'. The game chooses one of them. Leave it out when "
            + "there is only one.")]
    public IReadOnlyDictionary<string, WaveDifficulty>? Difficulties { get; init; }

    /// <summary>Gets the waves in their order.</summary>
    [DataValue("The waves, in the order in which they come.")]
    public required IReadOnlyList<EnemyWave> Waves { get; init; }

    internal static DataFormat<WavesFile> Format { get; } = new(
        "waves", version: 1, "Who comes when and from where.", EnemiesJson.Default.WavesFile);

    /// <summary>Reads the file, and finds enemies and marks that are not there.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>waves.json</c>.</param>
    /// <param name="enemies">The kinds of enemies.</param>
    /// <param name="map">The map with the marks, or null for open ground.</param>
    /// <returns>The waves.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static WavesFile Load(GameData data, string fileName, EnemiesFile enemies, TileMap? map)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(enemies);
        return data.ReadChecked(() =>
        {
            WavesFile file = data.Read(fileName, Format);
            byte[] contents = data.ReadBytes(fileName);
            string[] mistakes =
            [
                .. file.FindMistakes(enemies, map).Select(mistake =>
                    $"{fileName}, {JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}"),
            ];

            return mistakes.Length == 0 ? file : throw new ShvlchckException(EnemyErrorCodes.WrongWaves, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>Finds what no schema can find, with the place of each mistake in the file.</summary>
    internal IEnumerable<(string Path, string Message)> FindMistakes(EnemiesFile enemies, TileMap? map)
    {
        if (Waves.Count == 0)
        {
            yield return ("waves", "There is no wave. Add at least one.");
        }

        for (int wave = 0; wave < Waves.Count; wave++)
        {
            if (Waves[wave].Comes.Count == 0)
            {
                yield return ($"waves[{wave}].comes", "Nobody comes in this wave. Add at least one kind of enemy, or remove the wave.");
            }

            for (int index = 0; index < Waves[wave].Comes.Count; index++)
            {
                foreach ((string Path, string Message) mistake in FindMistakes(Waves[wave].Comes[index], $"waves[{wave}].comes[{index}]", enemies, map))
                {
                    yield return mistake;
                }
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(WaveArrival arrival, string path, EnemiesFile enemies, TileMap? map)
    {
        if (!enemies.Enemies.ContainsKey(arrival.Enemy))
        {
            yield return ($"{path}.enemy", $"There is no enemy '{arrival.Enemy}'. The enemies are {EnemiesFile.ListNames(enemies.Enemies.Keys)}.");
        }

        if (arrival.From is FromMarks from && map?.Marks.Any(mark => mark.Name == from.Mark) != true)
        {
            string[] names = [.. (map?.Marks ?? []).Select(mark => mark.Name).Distinct()];
            yield return (
                $"{path}.from.mark",
                $"There is no mark '{from.Mark}' in the map. The marks are {EnemiesFile.ListNames(names)}. Add it to the legend and the rows of the "
                    + "map, or let them come from the 'edges'.");
        }
    }
}

/// <summary>How easy or hard waves are, for data files.</summary>
public sealed record WaveDifficulty
{
    /// <summary>Gets how many come, compared with the waves in the file.</summary>
    [DataValue(
        "How many come. 1 is as many as the waves say, and 0.5 is half of them. Somebody who comes alone, such as a boss, always comes alone.",
        Minimum = 0.05,
        Maximum = 5)]
    public required float HowMany { get; init; }

    /// <summary>Gets how fast they come, compared with the waves in the file.</summary>
    [DataValue("How fast they come. With 2, all times of the waves are half as long.", Minimum = 0.05, Maximum = 5)]
    public required float HowFast { get; init; }

    /// <summary>Gets how fast the enemies are.</summary>
    [DataValue(
        "How fast all enemies are. With 1.25, their warnings, dashes and pauses take 1.25 times less long. No warning gets shorter than 0.4 "
            + "seconds.",
        Minimum = 0.25,
        Maximum = 4)]
    public required float Tempo { get; init; }
}

/// <summary>One wave, for data files. It is over when everybody who came in it is beaten.</summary>
public sealed record EnemyWave
{
    /// <summary>Gets when it begins.</summary>
    [DataValue("When it begins.")]
    public required WaveBeginning Begins { get; init; }

    /// <summary>Gets who comes.</summary>
    [DataValue("Who comes. All of them begin at the same time, unless one has 'afterSeconds'.")]
    public required IReadOnlyList<WaveArrival> Comes { get; init; }
}

/// <summary>When a wave begins, for data files.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(BeginsAfterSeconds), "afterSeconds")]
[JsonDerivedType(typeof(BeginsWhenBeaten), "whenBeaten")]
public abstract record WaveBeginning
{
    private protected WaveBeginning()
    {
    }

    /// <summary>Gets how long it takes.</summary>
    [DataValue(
        "How long it takes, in seconds: for 'afterSeconds' since the wave before began, whether it is beaten or not, and for 'whenBeaten' since "
            + "everybody was beaten.",
        Minimum = 0,
        Maximum = 3600)]
    public required float Seconds { get; init; }
}

/// <summary>It begins some time after the wave before began. The first wave counts from the beginning.</summary>
public sealed record BeginsAfterSeconds : WaveBeginning;

/// <summary>It begins when everybody of all waves before is beaten.</summary>
public sealed record BeginsWhenBeaten : WaveBeginning;

/// <summary>One kind of enemy in a wave, for data files.</summary>
public sealed record WaveArrival
{
    /// <summary>Gets the kind of enemy.</summary>
    [DataValue("The kind of enemy, which is one of those in the file with the enemies, such as enemies.json.")]
    public required string Enemy { get; init; }

    /// <summary>Gets how many come.</summary>
    [DataValue("How many come.", Minimum = 1, Maximum = 1000)]
    public required int Count { get; init; }

    /// <summary>Gets how long it takes until all of them are there, or null for all at once.</summary>
    [DataValue(
        "Over how many seconds they come, one after the other at equal times. Leave it out when all come at once.",
        Minimum = 0,
        Maximum = 600)]
    public float? OverSeconds { get; init; }

    /// <summary>Gets how long after the beginning of the wave the first one comes, or null for at once.</summary>
    [DataValue("How long after the beginning of the wave the first one comes, in seconds. Leave it out for at once.", Minimum = 0, Maximum = 600)]
    public float? AfterSeconds { get; init; }

    /// <summary>Gets where they come from.</summary>
    [DataValue("Where they come from.")]
    public required WavePlace From { get; init; }
}

/// <summary>Where enemies of a wave come from, for data files.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(FromMarks), "marks")]
[JsonDerivedType(typeof(FromEdges), "edges")]
public abstract record WavePlace
{
    private protected WavePlace()
    {
    }
}

/// <summary>They come from places that are marked in the map.</summary>
public sealed record FromMarks : WavePlace
{
    /// <summary>Gets the name of the mark.</summary>
    [DataValue(
        "The name of a mark in the map. When several tiles have it, chance picks one for each enemy. When the hero stands too close to all of "
            + "them for more than three seconds, they come from anywhere else.")]
    public required string Mark { get; init; }
}

/// <summary>They come from just outside of what the camera shows.</summary>
public sealed record FromEdges : WavePlace;
