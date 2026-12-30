// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;

namespace Shvlchck.Enemies;

/// <summary>Every kind of enemy in a game: how much it can take, and how it gets around.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>enemies.json</c>. The format is <c>schemas/enemies.schema.json</c>. What only the
/// game knows, such as pictures, sounds and points, belongs into a file of the game, under the same names.
/// </remarks>
public sealed record EnemiesFile
{
    private const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    private const string EnemiesPath = "enemies";

    /// <summary>Gets how the enemies make room for each other.</summary>
    [DataValue("How the enemies make room for each other and for whomever they follow.")]
    public required MakingRoom MakesRoom { get; init; }

    /// <summary>Gets the kinds of enemies by their names.</summary>
    [DataValue(
        "The kinds of enemies, by names of your own, such as 'rat'. A name has only lowercase letters, digits and hyphens.")]
    public required IReadOnlyDictionary<string, EnemySettings> Enemies { get; init; }

    internal static DataFormat<EnemiesFile> Format { get; } = new(
        "enemies", version: 1, "Every kind of enemy in the game.", EnemiesJson.Default.EnemiesFile);

    /// <summary>Reads the file.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>enemies.json</c>.</param>
    /// <returns>The kinds of enemies.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static EnemiesFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        EnemiesFile file = data.Read(fileName, Format);
        byte[] contents = data.ReadBytes(fileName);
        string[] mistakes =
        [
            .. file.Enemies.Keys.Where(name => !Regex.IsMatch(name, NamePattern)).Select(name =>
                $"{fileName}, {JsonPlaceFinder.FindName(contents, EnemiesPath, name)}: An enemy cannot have the name '{name}'. It must be "
                    + "lowercase letters and digits, with hyphens between words, such as large-rat."),
        ];

        return mistakes.Length == 0
            ? file
            : throw new ShvlchckException(EnemyErrorCodes.WrongEnemies, string.Join(Environment.NewLine, mistakes));
    }

    /// <summary>Gives the settings of a kind of enemy.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such enemy. The message lists those that there are.</exception>
    public EnemySettings GetEnemy(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Enemies.TryGetValue(name, out EnemySettings? settings)
            ? settings
            : throw new ArgumentException(
                $"There is no enemy '{name}'. The enemies are {string.Join(", ", Enemies.Keys.Select(known => $"'{known}'"))}.", nameof(name));
    }
}

/// <summary>How enemies make room for each other, for data files.</summary>
public sealed record MakingRoom
{
    /// <summary>Gets how much room they like to have between them.</summary>
    [DataValue("How much room they like to have between their bodies, in tiles.", Minimum = 0, Maximum = 10)]
    public required float TilesApart { get; init; }

    /// <summary>Gets how fast they step aside at most.</summary>
    [DataValue(
        "How fast they step aside at most, in tiles per second. More keeps a crowd looser, and less looks calmer.",
        Minimum = 0,
        Maximum = 100)]
    public required float TilesPerSecond { get; init; }
}
