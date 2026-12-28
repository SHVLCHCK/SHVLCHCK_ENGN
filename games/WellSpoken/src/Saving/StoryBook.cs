// 261228_code
// 261228_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.SavedGames;

namespace Shvlchck.Games.WellSpoken.Saving;

/// <summary>
/// Keeps where the player is in up to three stories. It keeps the way there and nothing that follows from it, so an older saved game still
/// fits when a scene has changed.
/// </summary>
internal sealed class StoryBook
{
    /// <summary>How many stories can be saved.</summary>
    public const int Count = 3;

    private const string LineNumber = "line";
    private const char Separator = '|';
    private const string VisitMark = "visit";
    private const string FoundMark = "found";
    private const string NoAnswer = "-";

    private readonly SaveSlots slots;

    public StoryBook(PlayerFiles files, TextWriter? warnings = null)
    {
        slots = new SaveSlots(files, Count, warnings);
    }

    /// <summary>Whether there is a story to go on with.</summary>
    public bool HasStory => Newest is not null;

    /// <summary>The slot that was saved last and can be read, or null.</summary>
    public int? Newest => slots.Newest is int slot && Load(slot) is not null ? slot : null;

    /// <summary>The first slot with nothing in it, or null when all are used.</summary>
    public int? FirstEmpty => slots.FirstEmpty;

    public PlayerFileProblem Problem => slots.Problem;

    /// <summary>Gives the title of the scene where the story of a slot is, or null when the slot has no story.</summary>
    public string? GetTitle(int slot)
    {
        return slots.GetGame(slot)?.Title;
    }

    /// <summary>Keeps a position in place of the one before.</summary>
    /// <param name="slot">Which of the three stories, from 0.</param>
    /// <param name="position">Where the story is.</param>
    /// <param name="title">The title of the scene.</param>
    public void Save(int slot, StoryPosition position, string title)
    {
        GameMemory memory = new();
        memory.SetNumber(LineNumber, position.Line);

        foreach ((int index, StoryVisit visit) in position.Visits.Index())
        {
            memory.AddFact(Write(index, visit));
        }

        foreach (string fact in position.FoundFacts)
        {
            memory.AddFact($"{FoundMark}{Separator}{fact}");
        }

        StoryVisit last = position.Visits[^1];
        slots.Save(slot, memory, new SavedPlace(title, last.Scene, X: 0f, Y: 0f, last.Part));
    }

    /// <summary>Gives the kept position of a slot, or null without one.</summary>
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
            : new StoryPosition(visits, memory.GetNumber(LineNumber) ?? 0) { FoundFacts = ReadFoundFacts(memory) };
    }

    private static string[] ReadFoundFacts(GameMemory memory)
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
