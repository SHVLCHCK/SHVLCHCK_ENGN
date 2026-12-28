// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;

namespace Shvlchck.Games.WellSpoken.Saving;

/// <summary>Keeps the way to each chapter that the player has reached, so that it can be begun again.</summary>
internal sealed class Chapters
{
    private readonly SafePlayerFiles files;
    private readonly Dictionary<string, ChapterWay> ways;

    public Chapters(SafePlayerFiles files)
    {
        this.files = files;
        IReadOnlyDictionary<string, ChapterWay> kept = files.Read(ChaptersFile.FileName, ChaptersFile.Format)?.Ways
            ?? new Dictionary<string, ChapterWay>();
        ways = new Dictionary<string, ChapterWay>(kept, StringComparer.Ordinal);
    }

    public bool HasReached(string scene)
    {
        return ways.ContainsKey(scene);
    }

    /// <summary>Remembers the way of a story, when it stands at the first line of a chapter.</summary>
    /// <param name="position">Where the story is.</param>
    /// <param name="chapters">The files of the scenes that begin a chapter.</param>
    public void Remember(StoryPosition position, IReadOnlyList<string> chapters)
    {
        StoryVisit last = position.Visits[^1];
        bool isFirstOfScene = position.Visits.Count == 1 || position.Visits[^2].Scene != last.Scene;

        if (position.Line != 0 || !isFirstOfScene || !chapters.Contains(last.Scene, StringComparer.Ordinal))
        {
            return;
        }

        ways[last.Scene] = new ChapterWay
        {
            Visits = [.. position.Visits.Select(visit => new ChapterVisit { Scene = visit.Scene, Part = visit.Part, Answer = visit.Answer })],
            FoundFacts = position.FoundFacts,
        };
        files.Write(ChaptersFile.FileName, new ChaptersFile { Ways = ways }, ChaptersFile.Format);
    }

    /// <summary>Gives the position at the beginning of a chapter, or null when it was not reached.</summary>
    public StoryPosition? Find(string scene)
    {
        if (ways.GetValueOrDefault(scene) is not ChapterWay way || way.Visits.Count == 0)
        {
            return null;
        }

        StoryVisit[] visits = [.. way.Visits.Select(visit => new StoryVisit(visit.Scene, visit.Part, visit.Answer))];
        return new StoryPosition(visits, 0) { FoundFacts = way.FoundFacts };
    }
}
