// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>Keeps the way to each chapter that the player has reached, so that it can be begun again.</summary>
/// <remarks>It keeps them in the player's file <c>chapters.json</c>. A chapter begins with the first line of a scene that the game names.</remarks>
public sealed class Chapters
{
    private readonly SafePlayerFiles files;
    private readonly Dictionary<string, ChapterWay> ways;

    /// <summary>Reads which chapters the player has reached before.</summary>
    /// <param name="files">The files of the player. A damaged file counts as a new player.</param>
    public Chapters(SafePlayerFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        this.files = files;
        IReadOnlyDictionary<string, ChapterWay> kept = files.Read(ChaptersFile.FileName, ChaptersFile.Format)?.Ways
            ?? new Dictionary<string, ChapterWay>();
        ways = new Dictionary<string, ChapterWay>(kept, StringComparer.Ordinal);
    }

    /// <summary>Says whether a chapter was reached.</summary>
    /// <param name="scene">The name of the scene that begins it.</param>
    /// <returns>True when it was reached.</returns>
    public bool HasReached(string scene)
    {
        return ways.ContainsKey(scene);
    }

    /// <summary>Remembers the way of a story, when it stands at the first line of a chapter.</summary>
    /// <param name="position">Where the story is.</param>
    /// <param name="chapters">The names of the scenes that begin a chapter.</param>
    public void Remember(StoryPosition position, IReadOnlyList<string> chapters)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(chapters);
        StoryVisit last = position.Visits[^1];
        bool isFirstOfScene = position.Visits.Count == 1 || position.Visits[^2].Scene != last.Scene;

        if (position.Line != 0 || !isFirstOfScene || !chapters.Contains(last.Scene, StringComparer.Ordinal))
        {
            return;
        }

        ways[last.Scene] = new ChapterWay
        {
            Visits = [.. position.Visits.Select(visit => new ChapterVisit { Scene = visit.Scene, Part = visit.Part, Answer = visit.Answer })],
            FoundFacts = position.StartingFacts,
        };
        files.Write(ChaptersFile.FileName, new ChaptersFile { Ways = ways }, ChaptersFile.Format);
    }

    /// <summary>Finds the way to a chapter.</summary>
    /// <param name="scene">The name of the scene that begins it.</param>
    /// <returns>The position for <see cref="StoryProgress.Continue"/>, or null when the chapter was not reached.</returns>
    public StoryPosition? Find(string scene)
    {
        if (ways.GetValueOrDefault(scene) is not ChapterWay way || way.Visits.Count == 0)
        {
            return null;
        }

        StoryVisit[] visits = [.. way.Visits.Select(visit => new StoryVisit(visit.Scene, visit.Part, visit.Answer))];
        return new StoryPosition(visits, 0) { StartingFacts = way.FoundFacts };
    }
}
