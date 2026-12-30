// 261228_code
// 261228_documentation
using System.Globalization;
using Shvlchck.Core;

using Shvlchck.SavedGames;

namespace Shvlchck.Scenes;

/// <summary>
/// Keeps where the player is in one or more stories. It keeps the way there and nothing that follows from it, so an older saved game still fits when
/// a scene has changed.
/// </summary>
/// <remarks>
/// It uses the same files as <see cref="SaveSlots"/>, so a game needs only one of both. A game that keeps more than its story, such as where
/// somebody stands in a world, keeps the parts of a <see cref="StoryPosition"/> in its own <see cref="GameMemory"/>.
/// </remarks>
public sealed class StoryBook
{
    private const string LineNumber = "line";
    private const string DirectionsNumber = "directions";
    private const char Separator = '|';
    private const string VisitMark = "visit";
    private const string FoundMark = "found";
    private const string NoAnswer = "-";

    private readonly SaveSlots slots;

    /// <summary>Looks for saved stories.</summary>
    /// <param name="files">The files of the player.</param>
    /// <param name="count">How many stories can be saved.</param>
    /// <param name="warnings">Where to write what is wrong with a file, or null for the usual place.</param>
    public StoryBook(PlayerFiles files, int count = 3, TextWriter? warnings = null)
    {
        slots = new SaveSlots(files, count, warnings);
        Count = count;
    }

    /// <summary>Gets how many stories can be saved.</summary>
    public int Count { get; }

    /// <summary>Gets whether there is a story to go on with.</summary>
    public bool HasStory => Newest is not null;

    /// <summary>Gets the slot that was saved last, or null when there is none or it holds no story that can be read. Older slots are not looked at.</summary>
    public int? Newest => slots.Newest is int slot && Load(slot) is not null ? slot : null;

    /// <summary>Gets the first slot with nothing in it, or null when all are used.</summary>
    public int? FirstEmpty => slots.FirstEmpty;

    /// <summary>Gets what went wrong with the files, for telling the player.</summary>
    public PlayerFileProblem Problem => slots.Problem;

    /// <summary>Gives the title of the scene where the story of a slot is.</summary>
    /// <param name="slot">Which of the stories, from 0.</param>
    /// <returns>The title, or null when the slot has no story.</returns>
    public string? GetTitle(int slot)
    {
        return slots.GetGame(slot)?.Title;
    }

    /// <summary>Keeps a position in place of the one before.</summary>
    /// <param name="slot">Which of the stories, from 0.</param>
    /// <param name="position">Where the story is.</param>
    /// <param name="title">The title for a list of saved stories, usually that of the scene.</param>
    public void Save(int slot, StoryPosition position, string title)
    {
        ArgumentNullException.ThrowIfNull(position);
        GameMemory memory = new();
        memory.SetNumber(LineNumber, position.Line);

        if (position.DirectionsDone is int done)
        {
            memory.SetNumber(DirectionsNumber, done);
        }

        foreach ((int index, StoryVisit visit) in position.Visits.Index())
        {
            memory.AddFact(Write(index, visit));
        }

        foreach (string fact in position.StartingFacts)
        {
            memory.AddFact($"{FoundMark}{Separator}{fact}");
        }

        StoryVisit last = position.Visits[^1];
        slots.Save(slot, memory, new SavedPlace(title, last.Scene, X: 0f, Y: 0f, last.Part));
    }

    /// <summary>Gives the kept position of a slot.</summary>
    /// <param name="slot">Which of the stories, from 0.</param>
    /// <returns>The position for <see cref="StoryProgress.Continue"/>, or null when the slot has no story.</returns>
    public StoryPosition? Load(int slot)
    {
        if (slots.GetGame(slot) is not SavedGame saved)
        {
            return null;
        }

        // The numbers at the beginning have the same length, so the order of the texts is that of the way.
        GameMemory memory = new(saved);
        StoryVisit[] visits = [.. memory.Facts.Order(StringComparer.Ordinal).Select(Read).OfType<StoryVisit>()];
        return visits.Length == 0
            ? null
            : new StoryPosition(visits, memory.GetNumber(LineNumber) ?? 0)
            {
                StartingFacts = ReadStartingFacts(memory),
                DirectionsDone = memory.GetNumber(DirectionsNumber),
            };
    }

    private static string[] ReadStartingFacts(GameMemory memory)
    {
        string start = $"{FoundMark}{Separator}";
        return
        [
            .. memory.Facts.Where(fact => fact.StartsWith(start, StringComparison.Ordinal)).Select(fact => fact[start.Length..]).Order(StringComparer.Ordinal),
        ];
    }

    private static string Write(int index, in StoryVisit visit)
    {
        string answer = visit.Answer?.ToString(CultureInfo.InvariantCulture) ?? NoAnswer;
        return string.Join(Separator, VisitMark, index.ToString("D6", CultureInfo.InvariantCulture), visit.Scene, visit.Part, answer);
    }

    private static StoryVisit? Read(string fact)
    {
        if (fact.Split(Separator) is not [VisitMark, _, string scene, string part, string answer])
        {
            return null;
        }

        bool isAnswered = int.TryParse(answer, NumberStyles.None, CultureInfo.InvariantCulture, out int number);
        return new StoryVisit(scene, part, isAnswered ? number : null);
    }
}
