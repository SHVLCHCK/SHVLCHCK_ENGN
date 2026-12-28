// 261228_code
// 261228_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Scenes;

/// <summary>Something that was said, for the page with everything so far.</summary>
/// <param name="Line">The line, or null for what the player chose.</param>
/// <param name="Text">The words.</param>
/// <param name="Place">The place where it was said, which can have an echo, or null without places.</param>
public sealed record SaidLine(StoryLine? Line, string Text, string? Place);

/// <summary>
/// One player's way through a <see cref="Story"/>. A <see cref="Conversation"/> says the lines of a scene and takes the choices, and this
/// follows it: it remembers the way, sets the facts, knows who is on the stage, and leads from one scene to the next.
/// </summary>
/// <remarks>
/// It has no time in it: every line is there at once. A <see cref="SceneReader"/> lets the player read it. A test can go through a story with this
/// alone: call <c>Conversation.GoOn()</c> or <c>Conversation.Choose(answer)</c>, and then <see cref="Follow"/>.
/// </remarks>
public sealed class StoryProgress
{
    private readonly Story story;
    private readonly List<StoryVisit> visits;
    private readonly IReadOnlyList<string> startingFacts;
    private readonly HashSet<string> facts;
    private int linesBegun;

    private StoryProgress(Story story, IReadOnlyList<StoryVisit> visits, IReadOnlyList<string> startingFacts)
    {
        this.story = story;
        this.visits = [.. visits];
        this.startingFacts = startingFacts;
        facts = story.CreateFacts(startingFacts);
        Scene = story.Scenes[story.FirstScene];

        // Beginning a scene or going the way again makes the conversation before anybody sees this.
        Conversation = null!;
    }

    /// <summary>Gets the scene where the story is. After the end it is the last one.</summary>
    public StoryScene Scene { get; private set; }

    /// <summary>Gets the scene as a conversation. The box with the words leads on in it.</summary>
    public Conversation Conversation { get; private set; }

    /// <summary>Gets what the player did and heard, as names, with those that follow from the rules.</summary>
    public IReadOnlySet<string> Facts => facts;

    /// <summary>Gets the stage before the directions of the line.</summary>
    public Stage StageBefore { get; private set; } = Stage.Empty;

    /// <summary>Gets the stage while the line is said.</summary>
    public Stage Stage { get; private set; } = Stage.Empty;

    /// <summary>Gets the name of the ending, or null while the story goes on.</summary>
    public string? Ending { get; private set; }

    /// <summary>Gets everybody who can be in the story.</summary>
    internal IReadOnlyDictionary<string, SceneCastMember> Cast => story.Cast;

    /// <summary>Gets whether there was a choice before the one that may be open now.</summary>
    public bool CanGoBack => FindLastChoice() is not null;

    /// <summary>Gets the line that is said now, or null after the end.</summary>
    public StoryLine? Line => Conversation.Place is ConversationPlace place ? Scene.GetLines(place.Part)[place.Line] : null;

    /// <summary>Gets where the story is, for a saved game. After the end it is the last line.</summary>
    public StoryPosition Position => new([.. visits], Conversation.Place?.Line ?? GetLines(visits[^1]).Count - 1)
    {
        StartingFacts = startingFacts,
        DirectionsDone = DirectionsDone,
    };

    /// <summary>
    /// Gets or sets how many directions of the line have happened, while others still have to, or null once its words have begun. Only a
    /// <see cref="SceneReader"/> lets them happen one after the other, so it is the one that sets this.
    /// </summary>
    internal int? DirectionsDone { get; set; }

    /// <summary>Begins the story.</summary>
    /// <param name="story">All scenes.</param>
    /// <param name="startingFacts">
    /// The facts that are there from the start, or null for none. They come from the game, or from <see cref="Story.FindFactsForNextStory"/> after the
    /// story before.
    /// </param>
    /// <returns>The story at its first line.</returns>
    public static StoryProgress Begin(Story story, IReadOnlyList<string>? startingFacts = null)
    {
        ArgumentNullException.ThrowIfNull(story);
        StoryProgress progress = new(story, [], startingFacts ?? []);
        progress.BeginScene(story.Scenes[story.FirstScene]);
        return progress;
    }

    /// <summary>
    /// Goes on at a position. When the scenes have changed since, it is the last part of the way that still exists, and at worst the beginning
    /// of the story.
    /// </summary>
    /// <param name="story">All scenes.</param>
    /// <param name="position">Where the story was, from <see cref="Position"/>.</param>
    /// <returns>The story at that line.</returns>
    public static StoryProgress Continue(Story story, StoryPosition position)
    {
        ArgumentNullException.ThrowIfNull(story);
        ArgumentNullException.ThrowIfNull(position);
        List<StoryVisit> known = [.. position.Visits.Where(visit => FindPart(story, visit) is not null)];

        if (known.Count == 0)
        {
            return Begin(story, position.StartingFacts);
        }

        // Where the story was is gone, so the end of the part before is the nearest place.
        bool isLastKnown = known[^1] == position.Visits[^1];
        int lastLine = FindPart(story, known[^1])!.Lines.Count - 1;
        known[^1] = known[^1] with { Answer = null };
        int line = isLastKnown ? Math.Clamp(position.Line, 0, lastLine) : lastLine;
        StoryProgress progress = new(story, known, position.StartingFacts);
        progress.Replay(line);

        // The directions that are left belong to that one line.
        bool isSameLine = isLastKnown && line == position.Line;
        progress.DirectionsDone = isSameLine && position.DirectionsDone is int done ? Math.Clamp(done, 0, progress.Line!.Directions.Count) : null;
        return progress;
    }

    /// <summary>Goes back to the last choice before this place, where the player can choose anew. Without one, nothing changes.</summary>
    /// <returns>The story at that choice. This one stays as it is.</returns>
    public StoryProgress GoBack()
    {
        return FindLastChoice() is int index
            ? Continue(story, new StoryPosition([.. visits.Take(index), visits[index] with { Answer = null }], int.MaxValue) { StartingFacts = startingFacts })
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
            visits.Add(new StoryVisit(Scene.Name, Conversation.Place.Value.Part));
        }

        BeginLine();
        return true;
    }

    /// <summary>
    /// Lists what was said and chosen so far, with the line that is said now at the end. While the directions of that line happen, it is not
    /// said yet and not in the list, which is empty before the first line.
    /// </summary>
    /// <returns>Everything from the beginning of the story on, for a <see cref="SaidPage"/>.</returns>
    public IReadOnlyList<SaidLine> ListSaid()
    {
        List<SaidLine> said = [];
        Stage stage = Stage.Empty;
        string? scene = null;
        int linesSaidOfLastPart = Position.Line + (DirectionsDone is null ? 1 : 0);

        foreach ((int index, StoryVisit visit) in visits.Index())
        {
            stage = visit.Scene == scene ? stage : Stage.Empty;
            scene = visit.Scene;
            ConversationPart part = GetPart(visit);
            IReadOnlyList<StoryLine> lines = GetLines(visit);

            foreach (StoryLine line in index == visits.Count - 1 ? lines.Take(linesSaidOfLastPart) : lines)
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

    private static ConversationPart? FindPart(Story story, in StoryVisit visit)
    {
        return story.Scenes.TryGetValue(visit.Scene, out StoryScene? scene) ? scene.Conversation.Parts.GetValueOrDefault(visit.Part) : null;
    }

    private ConversationPart GetPart(in StoryVisit visit)
    {
        return story.Scenes[visit.Scene].Conversation.Parts[visit.Part];
    }

    private IReadOnlyList<StoryLine> GetLines(in StoryVisit visit)
    {
        return story.Scenes[visit.Scene].GetLines(visit.Part);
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
            IReadOnlyList<StoryLine> lines = GetLines(visit);

            foreach (string fact in GetPart(visit).Sets ?? [])
            {
                AddFact(fact);
            }

            foreach (StoryLine said in index == visits.Count - 1 ? lines.Take(line + 1) : lines)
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
        if (Scene.Next is IReadOnlyList<SceneWay> ways)
        {
            BeginScene(story.Scenes[ways.First(way => way.IsOpen(facts)).Scene]);
        }
        else
        {
            Ending = Scene.Ending;
        }
    }

    private void BeginScene(StoryScene scene)
    {
        Scene = scene;
        Stage = Stage.Empty;
        Conversation = new Conversation(scene.Conversation, facts.Contains, AddFact);
        visits.Add(new StoryVisit(scene.Name, Conversation.Place!.Value.Part));
        BeginLine();
    }

    private void BeginLine()
    {
        linesBegun = Conversation.LinesBegun;
        DirectionsDone = null;
        StageBefore = Stage.BeginLine();
        Stage = Stage.After(Line!, story.Cast);
    }

    private void AddFact(string fact)
    {
        story.AddFact(facts, fact);
    }
}
