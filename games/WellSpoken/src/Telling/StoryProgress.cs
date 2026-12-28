// 261227_code
// 261227_documentation
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>Something that was said, for the page with everything so far.</summary>
/// <param name="Line">The line, or null for what the player chose.</param>
/// <param name="Text">The words.</param>
/// <param name="Place">The place where it was said, which has an echo.</param>
internal sealed record SaidLine(SceneLine? Line, string Text, string? Place);

/// <summary>
/// One player's way through the story. The engine's <see cref="Conversation"/> says the lines of a scene and takes the choices, and this
/// follows it: it remembers the way, sets the facts, knows who is on the stage, and leads from one scene to the next.
/// </summary>
internal sealed class StoryProgress
{
    private readonly Story story;
    private readonly List<StoryVisit> visits;
    private readonly IReadOnlyList<string> foundFacts;
    private readonly HashSet<string> facts;
    private int linesBegun;

    private StoryProgress(Story story, IReadOnlyList<StoryVisit> visits, IReadOnlyList<string> foundFacts)
    {
        this.story = story;
        this.visits = [.. visits];
        this.foundFacts = foundFacts;
        facts = new HashSet<string>(foundFacts, StringComparer.Ordinal);
        Scene = story.Scenes[story.FirstScene];

        // Beginning a scene or going the way again makes the conversation before anybody sees this.
        Conversation = null!;
    }

    public StoryScene Scene { get; private set; }

    /// <summary>The engine's conversation of the scene. The box with the words leads on in it.</summary>
    public Conversation Conversation { get; private set; }

    /// <summary>What the player did and heard, as names.</summary>
    public IReadOnlySet<string> Facts => facts;

    /// <summary>The stage before the directions of the line.</summary>
    public Stage StageBefore { get; private set; } = Stage.Empty;

    /// <summary>The stage while the line is said.</summary>
    public Stage Stage { get; private set; } = Stage.Empty;

    /// <summary>The name of the ending, or null while the story goes on.</summary>
    public string? Ending { get; private set; }

    /// <summary>Whether there was a choice before the one that may be open now.</summary>
    public bool CanGoBack => FindLastChoice() is not null;

    /// <summary>The line that is said now, or null after the end.</summary>
    public SceneLine? Line => Conversation.Place is ConversationPlace place ? Scene.GetLine(place) : null;

    /// <summary>Where the story is. After the end it is the last line.</summary>
    public StoryPosition Position => new([.. visits], Conversation.Place?.Line ?? GetPart(visits[^1]).Lines.Count - 1)
    {
        FoundFacts = foundFacts,
    };

    /// <summary>Begins the story.</summary>
    /// <param name="story">All scenes.</param>
    /// <param name="foundFacts">The facts that are there from the start, from <see cref="JarForLater"/>. Without them there is no jar.</param>
    public static StoryProgress Begin(Story story, IReadOnlyList<string>? foundFacts = null)
    {
        StoryProgress progress = new(story, [], foundFacts ?? []);
        progress.BeginScene(story.Scenes[story.FirstScene]);
        return progress;
    }

    /// <summary>
    /// Goes on at a position. When the scenes have changed since, it is the last part of the way that still exists, and at worst the beginning
    /// of the story.
    /// </summary>
    public static StoryProgress Continue(Story story, StoryPosition position)
    {
        List<StoryVisit> known = [.. position.Visits.Where(visit => FindPart(story, visit) is not null)];

        if (known.Count == 0)
        {
            return Begin(story, position.FoundFacts);
        }

        // Where the story was is gone, so the end of the part before is the nearest place.
        bool isLastKnown = known[^1] == position.Visits[^1];
        int lastLine = FindPart(story, known[^1])!.Lines.Count - 1;
        known[^1] = known[^1] with { Answer = null };
        StoryProgress progress = new(story, known, position.FoundFacts);
        progress.Replay(isLastKnown ? Math.Clamp(position.Line, 0, lastLine) : lastLine);
        return progress;
    }

    /// <summary>Goes back to the last choice before this place, where the player can choose anew. Without one, nothing changes.</summary>
    public StoryProgress GoBack()
    {
        return FindLastChoice() is int index
            ? Continue(story, new StoryPosition([.. visits.Take(index), visits[index] with { Answer = null }], int.MaxValue) { FoundFacts = foundFacts })
            : this;
    }

    /// <summary>Follows the conversation after something may have led on in it. At the end of a scene the next one begins.</summary>
    /// <returns>True when another line is said now, or when the story is over.</returns>
    public bool Follow()
    {
        if (Ending is not null || (!Conversation.IsOver && Conversation.LinesBegun == linesBegun))
        {
            return false;
        }

        if (Conversation.IsOver)
        {
            KeepAnswer();
            BeginNextScene();
            return true;
        }

        if (Conversation.Place!.Value.Line == 0)
        {
            KeepAnswer();
            visits.Add(new StoryVisit(Scene.FileName, Conversation.Place.Value.Part));
        }

        BeginLine();
        return true;
    }

    /// <summary>Lists what was said and chosen so far, with the line that is said now at the end.</summary>
    public IReadOnlyList<SaidLine> ListSaid()
    {
        List<SaidLine> said = [];
        Stage stage = Stage.Empty;
        string? scene = null;
        int lastLine = Position.Line;

        foreach ((int index, StoryVisit visit) in visits.Index())
        {
            stage = visit.Scene == scene ? stage : Stage.Empty;
            scene = visit.Scene;
            ScenePart part = GetPart(visit);

            foreach (SceneLine line in index == visits.Count - 1 ? part.Lines.Take(lastLine + 1) : part.Lines)
            {
                stage = stage.After(line, story.Cast);
                said.Add(new SaidLine(line, line.Says, stage.Place));
            }

            if (visit.Answer is int answer && answer < (part.Choices?.Count ?? 0))
            {
                said.Add(new SaidLine(null, part.Choices![answer].Text, stage.Place));
            }
        }

        return said;
    }

    private static ScenePart? FindPart(Story story, in StoryVisit visit)
    {
        return story.Scenes.TryGetValue(visit.Scene, out StoryScene? scene) ? scene.File.Parts.GetValueOrDefault(visit.Part) : null;
    }

    private ScenePart GetPart(in StoryVisit visit)
    {
        return story.Scenes[visit.Scene].File.Parts[visit.Part];
    }

    private int? FindLastChoice()
    {
        for (int index = visits.Count - 1; index >= 0; index--)
        {
            if (visits[index].Answer is not null && GetPart(visits[index]).Choices is { Count: > 0 })
            {
                return index;
            }
        }

        return null;
    }

    /// <summary>Goes the whole way again without saying anything, up to a line of its last part.</summary>
    private void Replay(int line)
    {
        string? scene = null;

        foreach ((int index, StoryVisit visit) in visits.Index())
        {
            Stage = visit.Scene == scene ? Stage : Stage.Empty;
            scene = visit.Scene;
            ScenePart part = GetPart(visit);

            foreach (string fact in part.Sets ?? [])
            {
                AddFact(fact);
            }

            foreach (SceneLine said in index == visits.Count - 1 ? part.Lines.Take(line + 1) : part.Lines)
            {
                StageBefore = Stage.BeginLine();
                Stage = Stage.After(said, story.Cast);
            }
        }

        Scene = story.Scenes[visits[^1].Scene];
        Conversation = new Conversation(Scene.Conversation, facts.Contains, AddFact, new ConversationPlace(visits[^1].Part, line));
        linesBegun = Conversation.LinesBegun;
    }

    private void KeepAnswer()
    {
        if (Conversation.Answer is ConversationChoice chosen)
        {
            int answer = GetPart(visits[^1]).Choices!.Index().First(choice => ReferenceEquals(choice.Item, chosen)).Index;
            visits[^1] = visits[^1] with { Answer = answer };
        }
    }

    private void BeginNextScene()
    {
        if (Scene.File.Next is IReadOnlyList<SceneWay> ways)
        {
            BeginScene(story.Scenes[ways.First(way => way.IsOpen(facts)).Scene]);
        }
        else
        {
            Ending = Scene.File.Ending;
        }
    }

    private void BeginScene(StoryScene scene)
    {
        Scene = scene;
        Stage = Stage.Empty;
        Conversation = new Conversation(scene.Conversation, facts.Contains, AddFact);
        visits.Add(new StoryVisit(scene.FileName, Conversation.Place!.Value.Part));
        BeginLine();
    }

    private void BeginLine()
    {
        linesBegun = Conversation.LinesBegun;
        StageBefore = Stage.BeginLine();
        Stage = Stage.After(Line!, story.Cast);
    }

    private void AddFact(string fact)
    {
        StoryFacts.Add(facts, fact, story.Rules);
    }
}

/// <summary>Sets facts, together with those that follow from them by the rules.</summary>
internal static class StoryFacts
{
    public static void Add(HashSet<string> facts, string fact, IReadOnlyList<StoryRule> rules)
    {
        if (!facts.Add(fact))
        {
            return;
        }

        // The fact of one rule can be what another one waits for.
        while (rules.FirstOrDefault(rule => !facts.Contains(rule.Sets) && rule.IsFulfilled(facts)) is StoryRule fulfilled)
        {
            facts.Add(fulfilled.Sets);
        }
    }
}
