// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;

namespace Shvlchck.Finds;

/// <summary>
/// The things, chests and doors of a game, from <c>finds.json</c>. Load it once. <see cref="CarriedThings"/> says what somebody carries,
/// <see cref="ChestsAndDoors"/> opens them on a map, and <see cref="FindsCheck"/> finds out whether a player can get to everything.
/// </summary>
/// <remarks>The format is <c>schemas/finds.schema.json</c>.</remarks>
public sealed class FindsFile
{
    internal const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    internal const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words, such as gate-key";
    internal const string TextPattern = @"\S";
    internal const string TextPatternMeaning = "text that is not blank";

    private static readonly IReadOnlyDictionary<string, ChestEntry> NoChests = new Dictionary<string, ChestEntry>();
    private static readonly IReadOnlyDictionary<string, DoorEntry> NoDoors = new Dictionary<string, DoorEntry>();
    private static readonly IReadOnlyDictionary<string, string> NoFacts = new Dictionary<string, string>();

    private readonly byte[] contents;

    private FindsFile(FindsFileContents file, byte[] contents, string fileName)
    {
        this.contents = contents;
        FileName = fileName;
        Things = file.Things;
        Chests = file.Chests ?? NoChests;
        Doors = file.Doors ?? NoDoors;
        Gifts = file.Gifts ?? NoFacts;
        Takes = file.Takes ?? NoFacts;
    }

    /// <summary>Gets the name of the file, for messages.</summary>
    public string FileName { get; }

    /// <summary>Gets the things that can be carried, by their names.</summary>
    public IReadOnlyDictionary<string, ThingEntry> Things { get; }

    /// <summary>Gets the chests, by the mark of their tile.</summary>
    public IReadOnlyDictionary<string, ChestEntry> Chests { get; }

    /// <summary>Gets the doors, by the mark of their tiles.</summary>
    public IReadOnlyDictionary<string, DoorEntry> Doors { get; }

    /// <summary>Gets what is given, by the fact that brings it.</summary>
    public IReadOnlyDictionary<string, string> Gifts { get; }

    /// <summary>Gets what is taken, by the fact that takes it.</summary>
    public IReadOnlyDictionary<string, string> Takes { get; }

    /// <summary>Gives the fact that is set when a thing is carried for the first time, which is <c>found-</c> and its name.</summary>
    /// <param name="thing">The name of the thing.</param>
    /// <returns>The fact.</returns>
    public static string GetFoundFact(string thing)
    {
        return "found-" + thing;
    }

    /// <summary>Gives the fact that is set when a chest or a door is opened, which is <c>opened-</c> and its name.</summary>
    /// <param name="name">The name of the chest or the door.</param>
    /// <returns>The fact.</returns>
    public static string GetOpenedFact(string name)
    {
        return "opened-" + name;
    }

    /// <summary>Reads the file and finds the mistakes that no schema can find.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>finds.json</c>.</param>
    /// <returns>The rules.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns.
    /// </exception>
    public static FindsFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            FindsFileContents file = data.Read(fileName, FindsFileContents.Format);
            FindsFile rules = new(file, data.ReadBytes(fileName), fileName);
            string[] mistakes = [.. FindsFileCheck.FindMistakes(rules)];

            return mistakes.Length == 0
                ? rules
                : throw new ShvlchckException(FindsErrorCodes.WrongFinds, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>
    /// Gives every fact that these chests, doors and things can set. Hand it to the check of the conversations, so that a conversation may
    /// ask for one of them.
    /// </summary>
    /// <returns>The facts.</returns>
    public IReadOnlyList<string> ListFacts()
    {
        return
        [
            .. Things.Keys.Select(GetFoundFact),
            .. Chests.Keys.Concat(Doors.Keys).Select(GetOpenedFact),
            .. Chests.Values.SelectMany(chest => chest.Sets ?? []),
        ];
    }

    internal static bool IsPossibleName(string name)
    {
        return !name.EndsWith('\n') && Regex.IsMatch(name, NamePattern);
    }

    /// <summary>Writes a mistake with the place of an entry, such as <c>chests.lane-chest</c>.</summary>
    internal string Describe(string group, string name, string message)
    {
        return $"{FileName}, {JsonPlaceFinder.FindName(contents, group, name)}: {message}";
    }

    /// <summary>Writes a mistake at the value of a place, such as <c>things</c>.</summary>
    internal string Describe(string path, string message)
    {
        return $"{FileName}, {JsonPlaceFinder.FindValue(contents, path)}: {message}";
    }
}
