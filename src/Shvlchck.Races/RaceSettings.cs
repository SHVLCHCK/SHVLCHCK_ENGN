// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Races;

/// <summary>The rules of a race and its computer drivers. It comes from a file in the game's data, such as <c>race.json</c>.</summary>
/// <remarks>The format of the file is <c>schemas/race.schema.json</c>.</remarks>
public sealed record RaceSettings
{
    /// <summary>Gets the rules of the race.</summary>
    [DataValue("The rules of the race.")]
    public required RaceRules Rules { get; init; }

    /// <summary>Gets the levels that the game can choose from, such as easy and hard.</summary>
    [DataValue("How good the computer drivers are. The game chooses one of these levels for each race.")]
    public required IReadOnlyList<DriverLevel> Levels { get; init; }

    /// <summary>Gets the computer drivers. Without any, the player drives alone.</summary>
    [DataValue("The computer drivers. An empty list lets the player drive alone.")]
    public required IReadOnlyList<RaceDriver> Drivers { get; init; }

    /// <summary>Gets what all computer drivers have in common.</summary>
    [DataValue("What all computer drivers have in common.")]
    public required DriverHabits Habits { get; init; }

    /// <summary>Gets what keeps the computer drivers closer to the player, or null for a race that is fair.</summary>
    [DataValue("Keeps the computer drivers closer to the player. Left out, the race is fair.")]
    public CatchUpSettings? CatchUp { get; init; }

    internal static DataFormat<RaceSettings> Format { get; } = new(
        "race", version: 1, "The rules of a race and its computer drivers. One unit is one meter.", RacesJson.Default.RaceSettings);

    /// <summary>Reads a race from a file, and finds what does not fit together.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>race.json</c>.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static RaceSettings Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            RaceSettings race = data.Read(fileName, Format);
            (string Path, string Message)[] mistakes = [.. race.FindMistakes()];

            if (mistakes.Length == 0)
            {
                return race;
            }

            byte[] file = data.ReadBytes(fileName);
            throw new ShvlchckException(
                RaceErrorCodes.WrongRace,
                string.Join(
                    Environment.NewLine,
                    mistakes.Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(file, mistake.Path)}: {mistake.Message}")));
        });
    }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        Rules.ThrowIfWrong();
        Habits.ThrowIfWrong();
        CatchUp?.ThrowIfWrong();

        foreach (DriverLevel level in Levels)
        {
            level.ThrowIfWrong();
        }

        foreach (RaceDriver driver in Drivers)
        {
            driver.ThrowIfWrong();
        }

        foreach ((_, string message) in FindMistakes())
        {
            throw new ArgumentException(message);
        }
    }

    /// <exception cref="ArgumentException">Thrown when there is no such level. The message lists those that there are.</exception>
    internal DriverLevel GetLevel(string name)
    {
        return Levels.FirstOrDefault(level => level.Name == name)
            ?? throw new ArgumentException(
                $"The race has no level with the name '{name}'. It has {string.Join(", ", Levels.Select(level => $"'{level.Name}'"))}.",
                nameof(name));
    }

    /// <summary>Finds the mistakes that a schema cannot express, with the names that lead to them in the file.</summary>
    private IEnumerable<(string Path, string Message)> FindMistakes()
    {
        if (Levels.Count == 0)
        {
            yield return ("levels", "'levels' is empty. A race needs at least one level.");
        }

        if (Rules.PlayerStartPlace > Drivers.Count + 1)
        {
            yield return (
                "rules.playerStartPlace",
                $"'rules.playerStartPlace' is {Rules.PlayerStartPlace}, but with {Drivers.Count} drivers and the player, {Drivers.Count + 1} is the last place.");
        }

        foreach (int index in FindRepeated([.. Levels.Select(level => level.Name)]))
        {
            yield return ($"levels[{index}].name", $"There are two levels with the name '{Levels[index].Name}'. Give one of them another name.");
        }

        string[] names = [Rules.PlayerName, .. Drivers.Select(driver => driver.Name)];

        foreach (int index in FindRepeated(names))
        {
            yield return (
                $"drivers[{index - 1}].name", $"The name '{names[index]}' is there twice. Give each driver a name of its own, and not the one of the player.");
        }
    }

    /// <summary>Finds each name that was there before.</summary>
    private static IEnumerable<int> FindRepeated(string[] names)
    {
        return Enumerable.Range(0, names.Length).Where(index => Array.IndexOf(names, names[index]) < index);
    }
}
