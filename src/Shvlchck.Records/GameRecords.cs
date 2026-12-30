// 261230_code
// 261230_documentation
using System.Globalization;
using Shvlchck.Core;

namespace Shvlchck.Records;

/// <summary>
/// The best results of a player, such as high scores and best times. They are still there after a restart. <c>records.json</c> in the
/// game's data says which lists there are.
/// </summary>
/// <remarks>
/// Offer each result with <see cref="Offer"/>, which says which place it has. The results are kept in the player's <c>results.json</c>.<br/>
/// A damaged file or a full disk never stops the game: ask <see cref="SafePlayerFiles.Problem"/>. A file that cannot be read is kept under
/// another name when the next result is saved. Lists that the game does not have any more stay in the file.<br/>
/// The format is <c>schemas/records.schema.json</c>.
/// </remarks>
public sealed class GameRecords
{
    /// <summary>The name of the player's file with the results.</summary>
    public const string ResultsFileName = "results.json";

    private readonly IReadOnlyList<RecordListEntry> entries;
    private readonly SafePlayerFiles files;
    private readonly Dictionary<(string List, string? Part), ResultList> lists = [];

    /// <summary>What the file has for lists that the game does not have any more.</summary>
    private readonly List<ResultsEntry> unknown = [];

    private GameRecords(RecordsFile file, SafePlayerFiles files)
    {
        entries = file.Lists;
        this.files = files;
        ResultsFile? kept = files.Read(ResultsFileName, ResultsFile.Format);
        HasFile = kept is not null;

        foreach (ResultsEntry entry in kept?.Lists ?? [])
        {
            if (FindEntry(entry.Name) is null)
            {
                unknown.Add(entry);
            }
            else
            {
                AddOlder(entry.Name, entry.Results, entry.Part);
            }
        }
    }

    /// <summary>
    /// Gets whether the player had a file with results that could be read. When there is none, a game that kept its results in another file
    /// before can bring them with <see cref="AddOlder"/>.
    /// </summary>
    public bool HasFile { get; }

    /// <summary>Reads which lists the game has, and the results of the player.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the lists, such as <c>records.json</c>.</param>
    /// <param name="files">The player's files.</param>
    /// <param name="names">The lists that the game uses in its code, so that a missing one is found now. Null checks none.</param>
    /// <returns>The lists.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file with the lists is missing or has a mistake. The message lists the mistakes with their lines and columns. A
    /// mistake in the player's file throws nothing.
    /// </exception>
    public static GameRecords Load(GameData data, string fileName, SafePlayerFiles files, IReadOnlyList<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(files);
        return data.ReadChecked(() =>
        {
            RecordsFile file = data.Read(fileName, RecordsFile.Format);
            byte[] contents = data.ReadBytes(fileName);
            string[] mistakes = [.. FindMistakes(file, names ?? [])
                .Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}")];

            return mistakes.Length == 0
                ? new GameRecords(file, files)
                : throw new ShvlchckException(RecordErrorCodes.WrongLists, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>Gives the results of a list, with the best one first.</summary>
    /// <param name="list">The name of the list in the file.</param>
    /// <param name="part">The part of the list, such as a course, or null for a list without parts.</param>
    /// <returns>The results. There are none when nothing was offered yet.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such list. The message lists those that there are.</exception>
    public IReadOnlyList<GameResult> GetResults(string list, string? part = null)
    {
        _ = GetEntry(list);
        return lists.TryGetValue((list, part), out ResultList? results) ? results.Results : [];
    }

    /// <summary>Gives how many results a list keeps, for example to show empty lines too.</summary>
    /// <param name="list">The name of the list in the file.</param>
    /// <returns>The number from the file.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such list. The message lists those that there are.</exception>
    public int GetCount(string list)
    {
        return GetEntry(list).Count;
    }

    /// <summary>Gives the best value of a list.</summary>
    /// <param name="list">The name of the list in the file.</param>
    /// <param name="part">The part of the list, such as a course, or null for a list without parts.</param>
    /// <returns>The value, or null when there is no result yet. A time is in seconds.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such list. The message lists those that there are.</exception>
    public double? GetBest(string list, string? part = null)
    {
        IReadOnlyList<GameResult> results = GetResults(list, part);
        return results.Count == 0 ? null : results[0].Value;
    }

    /// <summary>Offers a result, and saves it when it is good enough for the list.</summary>
    /// <param name="list">The name of the list in the file.</param>
    /// <param name="value">The result. Give a time in seconds.</param>
    /// <param name="part">The part of the list, such as a course, or null for a list without parts. Any name can be used.</param>
    /// <param name="details">Numbers that belong to the result, such as the level that was reached, or null.</param>
    /// <returns>
    /// Its place in the list, or null when it was not good enough. 0 is the best, so it is a new best then. Of two equal results, the first
    /// one stays ahead.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when there is no such list. The message lists those that there are.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the result, or a number that belongs to it, is not a number.</exception>
    public int? Offer(string list, double value, string? part = null, IReadOnlyDictionary<string, double>? details = null)
    {
        ThrowIfNoNumber(value, nameof(value));

        foreach (double number in details?.Values ?? [])
        {
            ThrowIfNoNumber(number, nameof(details));
        }

        // A copy, so that nothing changes when the game uses its own again.
        IReadOnlyDictionary<string, double>? kept = details is null ? null : new Dictionary<string, double>(details);
        int? place = GetList(list, part).Add(new GameResult { Value = value, Details = kept });

        if (place is not null)
        {
            Save();
        }

        return place;
    }

    /// <summary>
    /// Adds results from before the game used these lists. Nothing is saved yet: that happens with the next result that is good enough.
    /// Leave the old file where it is, and call this only while <see cref="HasFile"/> is false.
    /// </summary>
    /// <param name="list">The name of the list in the file.</param>
    /// <param name="results">The older results, in any order. Of equal ones, the first stays ahead.</param>
    /// <param name="part">The part of the list, such as a course, or null for a list without parts.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such list. The message lists those that there are.</exception>
    public void AddOlder(string list, IEnumerable<GameResult> results, string? part = null)
    {
        ArgumentNullException.ThrowIfNull(results);
        lists[(list, part)] = new ResultList(GetEntry(list), GetResults(list, part).Concat(results));
    }

    /// <summary>Writes a value of a list the way players read it: a time as 1:05.23, and a number as 1250 or 12.5.</summary>
    /// <param name="list">The name of the list in the file.</param>
    /// <param name="value">The value.</param>
    /// <returns>The text. A time is never rounded up, so nobody seems to be slower than the clock said.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such list. The message lists those that there are.</exception>
    public string Format(string list, double value)
    {
        return GetEntry(list).Kind == ResultKind.Time ? FormatTime(value) : value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>Writes down the best result of each list, for the state report of the game.</summary>
    /// <param name="state">The group to write into, such as <c>state.AddGroup("records")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("problem", files.Problem);
        state.AddList("lists", lists, static (group, entry) =>
        {
            group.Add("list", entry.Key.List);
            group.Add("part", entry.Key.Part);
            group.Add("count", entry.Value.Results.Count);

            if (entry.Value.Results.Count > 0)
            {
                group.Add("best", entry.Value.Results[0].Value);
            }
        });
    }

    private static string FormatTime(double seconds)
    {
        // A little is added, because 1.13 seconds are 1.1299999 in the computer.
        long hundredths = (long)Math.Floor((Math.Abs(seconds) * 100.0) + 0.0001);
        string sign = seconds < 0.0 ? "-" : string.Empty;
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}");
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(RecordsFile file, IReadOnlyList<string> names)
    {
        for (int index = 0; index < file.Lists.Count; index++)
        {
            string name = file.Lists[index].Name;

            if (file.Lists.Take(index).Any(entry => entry.Name == name))
            {
                yield return ($"lists[{index}].name", $"The list '{name}' is there twice. Give one of them another name.");
            }
        }

        foreach (string name in names.Where(name => file.Lists.All(entry => entry.Name != name)))
        {
            yield return ("lists", $"The game uses the list '{name}', which is not there. {Advise(file.Lists)}");
        }
    }

    private static string Advise(IReadOnlyList<RecordListEntry> entries)
    {
        return entries.Count == 0
            ? "Add it to 'lists'."
            : $"Add it to 'lists', or use one of these: {string.Join(", ", entries.Select(entry => entry.Name))}.";
    }

    private static void ThrowIfNoNumber(double value, string name)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "A result has to be a number that is not endless.");
        }
    }

    private RecordListEntry GetEntry(string list)
    {
        return FindEntry(list) ?? throw new ArgumentException($"There is no list '{list}'. {Advise(entries)}", nameof(list));
    }

    private RecordListEntry? FindEntry(string list)
    {
        return entries.FirstOrDefault(entry => entry.Name == list);
    }

    private ResultList GetList(string list, string? part)
    {
        if (!lists.TryGetValue((list, part), out ResultList? results))
        {
            results = new ResultList(GetEntry(list), []);
            lists.Add((list, part), results);
        }

        return results;
    }

    private void Save()
    {
        ResultsFile file = new()
        {
            Lists =
            [
                .. lists.Select(list => new ResultsEntry { Name = list.Key.List, Part = list.Key.Part, Results = list.Value.Results }),
                .. unknown,
            ],
        };
        files.Write(ResultsFileName, file, ResultsFile.Format);
    }
}
