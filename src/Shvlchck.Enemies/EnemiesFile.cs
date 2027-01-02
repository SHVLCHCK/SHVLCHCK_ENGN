// 270101_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Every kind of enemy in a game: how much it can take, how it gets around, and what it does.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>enemies.json</c>. The format is <c>schemas/enemies.schema.json</c>. What only the
/// game knows, such as pictures, sounds and points, belongs into a file of the game, under the same names.
/// </remarks>
public sealed record EnemiesFile
{
    /// <summary>Gets how the enemies make room for each other, or null in a view from the side.</summary>
    [DataValue(
        "How the enemies make room for each other and for whomever they follow. Those who go with 'walk' need it. Leave it out in a game that "
            + "is seen from the side, where nobody makes room.")]
    public MakingRoom? MakesRoom { get; init; }

    /// <summary>Gets how many can attack at the same time, or null for all.</summary>
    [DataValue(
        "How many can attack at the same time. The others wait for their turn, so nobody is hit from all sides at once. 2 or 3 is fair for one "
            + "hero. Leave it out for all.",
        Minimum = 1,
        Maximum = 10000)]
    public int? MostAttackersAtOnce { get; init; }

    /// <summary>Gets the kinds of enemies by their names.</summary>
    [DataValue(
        "The kinds of enemies, by names of your own, such as 'rat'. A name has only lowercase letters, digits and hyphens.")]
    public required IReadOnlyDictionary<string, EnemySettings> Enemies { get; init; }

    /// <summary>Gets the things that enemies leave by their names, or null for none.</summary>
    [DataValue(
        "The things that enemies leave with 'leaves', by names of your own, such as 'heart'. They lie there until the hero comes near. What they "
            + "do is a rule of the game. Leave it out when there are none.")]
    public IReadOnlyDictionary<string, DroppedThingSettings>? Things { get; init; }

    /// <summary>Gets the moves of the enemies, or null when none of them attacks. <see cref="Load"/> sets it.</summary>
    [JsonIgnore]
    public MovesFile? Moves { get; init; }

    internal static DataFormat<EnemiesFile> Format { get; } = new(
        "enemies", version: 1, "Every kind of enemy in the game.", EnemiesJson.Default.EnemiesFile);

    /// <summary>Reads the file, and finds everything that cannot work, also together with the moves.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>enemies.json</c>.</param>
    /// <param name="moves">The moves with which they attack. Null is enough when none of them attacks.</param>
    /// <returns>The kinds of enemies.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static EnemiesFile Load(GameData data, string fileName, MovesFile? moves = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            EnemiesFile file = data.Read(fileName, Format) with { Moves = moves };
            IReadOnlyList<string> mistakes = EnemiesCheck.FindMistakes(file, data.ReadBytes(fileName));

            return mistakes.Count == 0
                ? file
                : throw new ShvlchckException(
                    EnemyErrorCodes.WrongEnemies, string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {mistake}")));
        });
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
                $"There is no enemy '{name}'. The enemies are {ListNames(Enemies.Keys)}.", nameof(name));
    }

    /// <summary>Gives the settings of a thing.</summary>
    internal DroppedThingSettings GetThing(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Things?.GetValueOrDefault(name)
            ?? throw new ArgumentException($"There is no thing '{name}'. The things are {ListNames(Things?.Keys ?? [])}.", nameof(name));
    }

    internal static string ListNames(IEnumerable<string> names)
    {
        string list = string.Join(", ", names.Select(name => $"'{name}'"));
        return list.Length == 0 ? "none" : list;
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
