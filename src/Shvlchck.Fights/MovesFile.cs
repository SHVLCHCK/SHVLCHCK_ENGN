// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>Everything that somebody can do in a fight: the moves of the heroine as well as those of the smallest rat.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>moves.json</c>. The format is <c>schemas/moves.schema.json</c>. A move is a row of
/// parts, one after the other, such as <c>warn</c>, <c>strike</c> and <c>rest</c>. What flies or stays behind is described beside them, under
/// <c>shots</c> and <c>clouds</c>.<br/>
/// A game can also change a move while it runs, such as for a longer reach: copy the file with <c>with</c>, and give the copy to those who
/// come from then on.
/// </remarks>
public sealed record MovesFile
{
    internal const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    internal const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words, such as heavy-swing";
    internal const string MovesPath = "moves";
    internal const string ShotsPath = "shots";
    internal const string CloudsPath = "clouds";

    /// <summary>Gets the moves by their names.</summary>
    [DataValue(
        "The moves, by names of your own, such as 'swing'. A name has only lowercase letters, digits and hyphens. Each move is a list of "
            + "parts that follow each other.")]
    public required IReadOnlyDictionary<string, IReadOnlyList<MovePart>> Moves { get; init; }

    /// <summary>Gets the shots by their names, or null for none.</summary>
    [DataValue("The shots that 'shoot' sends off, by names of your own, such as 'spit'. Leave it out when nobody shoots.")]
    public IReadOnlyDictionary<string, ShotSettings>? Shots { get; init; }

    /// <summary>Gets the clouds by their names, or null for none.</summary>
    [DataValue("The clouds that 'leave' leaves, by names of your own, such as 'stink'. Leave it out when there are none.")]
    public IReadOnlyDictionary<string, CloudSettings>? Clouds { get; init; }

    internal static DataFormat<MovesFile> Format { get; } = new(
        "moves", version: 1, "What everybody can do in a fight.", FightsJson.Default.MovesFile);

    /// <summary>Reads the file, and finds moves without a part and names that are not there.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>moves.json</c>.</param>
    /// <returns>The moves.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static MovesFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            MovesFile file = data.Read(fileName, Format);
            IReadOnlyList<string> mistakes = MovesCheck.FindMistakes(file, data.ReadBytes(fileName));

            return mistakes.Count == 0
                ? file
                : throw new ShvlchckException(
                    FightErrorCodes.WrongMoves, string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {mistake}")));
        });
    }

    /// <summary>Gives the parts of a move.</summary>
    /// <param name="name">The name of the move.</param>
    /// <returns>Its parts.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such move. The message lists those that there are.</exception>
    public IReadOnlyList<MovePart> GetMove(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Moves.TryGetValue(name, out IReadOnlyList<MovePart>? parts)
            ? parts
            : throw new ArgumentException($"There is no move '{name}'. The moves are {ListNames(Moves.Keys)}.", nameof(name));
    }

    /// <summary>Says how long a move takes, from its first part to the end of its last one.</summary>
    /// <param name="name">The name of the move.</param>
    /// <returns>The time in seconds.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such move. The message lists those that there are.</exception>
    public float GetSeconds(string name)
    {
        return GetMove(name).Sum(part => part.Seconds);
    }

    /// <summary>Finds a move that only works in a fight that is seen from the side, or gives null.</summary>
    /// <returns>Such as "the part 'jump' in the move 'leap'", or null.</returns>
    internal string? FindWhatNeedsSideView()
    {
        foreach ((string name, IReadOnlyList<MovePart> parts) in Moves)
        {
            if (parts.Any(part => part is JumpPart))
            {
                return $"the part 'jump' in the move '{name}'";
            }

            if (parts.Any(part => part is ShootPart { TilesUp: not null }))
            {
                return $"'tilesUp' in the move '{name}'";
            }
        }

        return null;
    }

    internal ShotSettings GetShot(string name)
    {
        return Shots?.GetValueOrDefault(name)
            ?? throw new ArgumentException($"There is no shot '{name}'. The shots are {ListNames(Shots?.Keys ?? [])}.", nameof(name));
    }

    internal CloudSettings GetCloud(string name)
    {
        return Clouds?.GetValueOrDefault(name)
            ?? throw new ArgumentException($"There is no cloud '{name}'. The clouds are {ListNames(Clouds?.Keys ?? [])}.", nameof(name));
    }

    internal static string ListNames(IEnumerable<string> names)
    {
        string list = string.Join(", ", names.Select(name => $"'{name}'"));
        return list.Length == 0 ? "none" : list;
    }
}
