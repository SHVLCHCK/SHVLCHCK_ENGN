// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Tips;

/// <summary>
/// Tips that each player sees only once, at the moment when they need them. One shows at a time, and the most important one comes first.
/// </summary>
/// <remarks>
/// In each step, call <see cref="Need"/> for everything that would help now, and then <see cref="Step"/>. The game draws <see cref="Text"/>.
/// What was read is kept in the player's <c>tips.json</c>. A damaged file or a full disk never stops the game: ask
/// <see cref="SafePlayerFiles.Problem"/>. The format of the game's file is <c>schemas/tips.schema.json</c>.
/// </remarks>
public sealed class FirstTimeTips
{
    /// <summary>The name of the player's file with what was read.</summary>
    public const string PlayerFileName = "tips.json";

    private readonly IReadOnlyList<TipEntry> tips;
    private readonly Dictionary<string, int> numbers;
    private readonly SafePlayerFiles files;
    private readonly int stepsToStay;
    private readonly int stepsBetween;
    private readonly bool[] needed;
    private readonly HashSet<string> read;
    private bool areOn;
    private int? current;
    private int stepsLeft;

    private FirstTimeTips(TipsFile file, SafePlayerFiles files, int stepsPerSecond)
    {
        tips = file.Tips;
        this.files = files;
        numbers = tips.Select((tip, number) => (tip.Name, number)).ToDictionary(tip => tip.Name, tip => tip.number, StringComparer.Ordinal);
        needed = new bool[tips.Count];
        stepsToStay = (int)MathF.Ceiling(file.SecondsToStay * stepsPerSecond);
        stepsBetween = (int)MathF.Ceiling(file.SecondsBetween * stepsPerSecond);
        ReadTipsFile? kept = files.Read(PlayerFileName, ReadTipsFile.Format);
        areOn = kept?.AreOn ?? true;

        // Names that the game does not have any more stay in the file, in case they come back.
        read = new HashSet<string>(kept?.Read ?? [], StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets or sets whether the player wants tips. Connect it with a setting of your game. Turned on again, all tips begin anew, so this is
    /// also how a player sees them once more.
    /// </summary>
    public bool AreOn
    {
        get => areOn;
        set
        {
            if (areOn == value)
            {
                return;
            }

            areOn = value;

            if (value)
            {
                read.Clear();
            }

            Interrupt();
            stepsLeft = 0;
            Save();
        }
    }

    /// <summary>Gets the name of the tip that shows now, or null.</summary>
    public string? Current => current is int number ? tips[number].Name : null;

    /// <summary>Gets what the player should read now, or null.</summary>
    public string? Text => current is int number ? tips[number].Text : null;

    /// <summary>Reads the tips of the game, and what the player has read.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the tips, such as <c>tips.json</c>.</param>
    /// <param name="files">The player's files.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <param name="names">The tips that the game uses in its code, so that a missing one is found now. Null checks none.</param>
    /// <returns>The tips.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file with the tips is missing or has a mistake. The message lists the mistakes with their lines and columns. A
    /// mistake in the player's file throws nothing.
    /// </exception>
    public static FirstTimeTips Load(
        GameData data, string fileName, SafePlayerFiles files, int stepsPerSecond, IReadOnlyList<string>? names = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        return data.ReadChecked(() =>
        {
            TipsFile file = data.Read(fileName, TipsFile.Format);
            byte[] contents = data.ReadBytes(fileName);
            string[] mistakes = [.. FindMistakes(file, names ?? [])
                .Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}")];

            return mistakes.Length == 0
                ? new FirstTimeTips(file, files, stepsPerSecond)
                : throw new ShvlchckException(TipsErrorCodes.WrongTips, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>
    /// Says that a tip would help in this step. It counts until the next <see cref="Step"/>, so say it again for as long as it is true.
    /// A tip that was read does not come again, so the game does not have to ask.
    /// </summary>
    /// <param name="name">The name of the tip in the file.</param>
    /// <exception cref="ArgumentException">Thrown when there is no such tip. The message lists those that there are.</exception>
    public void Need(string name)
    {
        needed[GetNumber(name)] = true;
    }

    /// <summary>Goes on by one step. Do not call it while the game is paused, so that no time passes for a tip that nobody sees.</summary>
    public void Step()
    {
        if (stepsLeft > 0)
        {
            stepsLeft--;
        }

        if (current is not null && stepsToStay > 0 && stepsLeft == 0)
        {
            Close();
        }
        else if (current is null && areOn && stepsLeft == 0 && FindMostImportant() is int number)
        {
            current = number;
            stepsLeft = stepsToStay;
        }

        Array.Clear(needed);
    }

    /// <summary>
    /// Closes the tip that shows, because the player has read it. It does not come again, unless the player turns tips off and on with
    /// <see cref="AreOn"/>. Without a tip, this does nothing.
    /// </summary>
    public void Close()
    {
        if (current is int number)
        {
            _ = read.Add(tips[number].Name);
            current = null;
            stepsLeft = stepsBetween;
            Save();
        }
    }

    /// <summary>
    /// Takes the tip away before it was read, such as when the player leaves the place that it is about. It comes again when it is needed the
    /// next time.
    /// </summary>
    public void Interrupt()
    {
        if (current is not null)
        {
            current = null;
            stepsLeft = 0;
        }
    }

    /// <summary>Says whether the player has read a tip.</summary>
    /// <param name="name">The name of the tip in the file.</param>
    /// <returns>True when they closed it, or it was there long enough.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such tip. The message lists those that there are.</exception>
    public bool WasRead(string name)
    {
        return read.Contains(tips[GetNumber(name)].Name);
    }

    /// <summary>Writes down what shows and what was read, for the state report of the game.</summary>
    /// <param name="state">The group to write into, such as <c>state.AddGroup("tips")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("areOn", areOn);
        state.Add("current", Current);
        state.Add("read", string.Join(", ", tips.Where(tip => read.Contains(tip.Name)).Select(tip => tip.Name)));
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(TipsFile file, IReadOnlyList<string> names)
    {
        for (int index = 0; index < file.Tips.Count; index++)
        {
            TipEntry tip = file.Tips[index];

            if (file.Tips.Take(index).Any(other => other.Name == tip.Name))
            {
                yield return ($"tips[{index}].name", $"The tip '{tip.Name}' is there twice. Give one of them another name.");
            }

            if (string.IsNullOrWhiteSpace(tip.Text))
            {
                yield return ($"tips[{index}].text", $"The tip '{tip.Name}' says nothing. Write a short sentence.");
            }
        }

        foreach (string name in names.Where(name => file.Tips.All(tip => tip.Name != name)))
        {
            yield return ("tips", $"The game uses the tip '{name}', which is not there. {Advise(file.Tips)}");
        }
    }

    private static string Advise(IReadOnlyList<TipEntry> tips)
    {
        return tips.Count == 0
            ? "Add it to 'tips'."
            : $"Add it to 'tips', or use one of these: {string.Join(", ", tips.Select(tip => tip.Name))}.";
    }

    private int GetNumber(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return numbers.TryGetValue(name, out int number)
            ? number
            : throw new ArgumentException($"There is no tip '{name}'. {Advise(tips)}", nameof(name));
    }

    private int? FindMostImportant()
    {
        for (int number = 0; number < tips.Count; number++)
        {
            if (needed[number] && !read.Contains(tips[number].Name))
            {
                return number;
            }
        }

        return null;
    }

    private void Save()
    {
        ReadTipsFile file = new() { AreOn = areOn, Read = [.. read.Order(StringComparer.Ordinal)] };
        _ = files.Write(PlayerFileName, file, ReadTipsFile.Format);
    }
}
