// 261228_code
// 261228_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Scenes;

/// <summary>What trying every way through the story found.</summary>
/// <param name="Mistakes">What is wrong. It is empty when all is well.</param>
/// <param name="Endings">The endings that can be reached.</param>
/// <param name="SituationCount">How many different situations there are.</param>
public sealed record StoryReport(IReadOnlyList<string> Mistakes, IReadOnlySet<string> Endings, int SituationCount);

/// <summary>
/// Reads a story in every way that a player could, without a window. It finds ways that never end, lines, choices and endings that nobody can
/// reach, and people who speak or do something without being there. Let a test of your game call it after each change of the story.
/// </summary>
/// <remarks>
/// It plays with the same <see cref="Conversation"/>, <see cref="Stage"/> and rules as the game. Two ways that lead to the same part with
/// the same people on the stage are the same from there on, when they also agree in the facts that something later asks for. Such a situation
/// is tried only once, so the time grows with the length of the story and not with the number of ways.
/// </remarks>
public sealed class StoryExplorer
{
    private readonly Story story;
    private readonly FactRelevance relevance;
    private readonly Dictionary<string, Situation> situations = new(StringComparer.Ordinal);
    private readonly Stack<Situation> untried = new();
    private readonly HashSet<(string Scene, string Part)> partsSeen = [];
    private readonly HashSet<(string Scene, string Part, int Choice)> choicesSeen = [];
    private readonly HashSet<string> endings = new(StringComparer.Ordinal);

    /// <summary>All facts that a story can begin with, each time as a text. New ones are another beginning to try.</summary>
    private readonly HashSet<string> beginnings = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, string> stageMistakes = new(StringComparer.Ordinal);

    /// <summary>Feelings of people who are not there, by the line and the name. The value says how the story gets there.</summary>
    private readonly SortedDictionary<string, string> feelingsOfNobody = new(StringComparer.Ordinal);

    /// <summary>The same places where the person was there on another way.</summary>
    private readonly HashSet<string> feelingsOfSomebody = new(StringComparer.Ordinal);

    private StoryExplorer(Story story)
    {
        this.story = story;
        relevance = new FactRelevance(story);
    }

    /// <summary>
    /// Tries every way, first without any fact, and then with everything that a story can leave behind for the next one.
    /// </summary>
    /// <param name="story">The story.</param>
    /// <param name="startingFacts">
    /// Other facts that the game can begin the story with. Each list is one beginning to try. Null means that the game never does.
    /// </param>
    /// <returns>What was found.</returns>
    public static StoryReport Explore(Story story, IEnumerable<IReadOnlyList<string>>? startingFacts = null)
    {
        ArgumentNullException.ThrowIfNull(story);
        return new StoryExplorer(story).Explore(startingFacts ?? []);
    }

    private StoryReport Explore(IEnumerable<IReadOnlyList<string>> startingFacts)
    {
        BeginStory([]);

        foreach (IReadOnlyList<string> facts in startingFacts)
        {
            BeginStory([.. facts.Order(StringComparer.Ordinal)]);
        }

        while (untried.TryPop(out Situation? situation))
        {
            Try(situation);
        }

        IEnumerable<string> feelings = feelingsOfNobody.Where(feeling => !feelingsOfSomebody.Contains(feeling.Key)).Select(feeling => feeling.Value);
        return new StoryReport([.. stageMistakes.Values, .. feelings, .. FindStuck(), .. FindUnreached()], endings, situations.Count);
    }

    private void Try(Situation situation)
    {
        StoryScene scene = story.Scenes[situation.Scene];
        ConversationPart part = scene.Conversation.Parts[situation.Part];
        Stage stage = situation.Stage;

        foreach ((int index, StoryLine line) in scene.GetLines(situation.Part).Index())
        {
            stage = Perform(situation, stage, line, index);
        }

        int choiceCount = OpenAtLastLine(situation, new HashSet<string>(situation.Facts)).Choices.Count;

        for (int choice = 0; choice < Math.Max(1, choiceCount); choice++)
        {
            HashSet<string> facts = new(situation.Facts, StringComparer.Ordinal);
            Conversation conversation = OpenAtLastLine(situation, facts);
            string? answer = null;

            if (choiceCount > 0)
            {
                ConversationChoice chosen = conversation.Choices[choice];
                answer = chosen.Text;
                choicesSeen.Add((situation.Scene, situation.Part, FindIndex(part.Choices!, chosen)));
                conversation.Choose(choice);
            }
            else
            {
                conversation.GoOn();
            }

            GoOn(situation, conversation, facts, stage, answer);
        }
    }

    private static int FindIndex(IReadOnlyList<ConversationChoice> choices, ConversationChoice chosen)
    {
        return choices.Index().First(choice => ReferenceEquals(choice.Item, chosen)).Index;
    }

    private Conversation OpenAtLastLine(Situation situation, HashSet<string> facts)
    {
        StoryScene scene = story.Scenes[situation.Scene];
        ConversationPlace lastLine = new(situation.Part, scene.Conversation.Parts[situation.Part].Lines.Count - 1);
        return new Conversation(scene.Conversation, facts.Contains, fact => story.AddFact(facts, fact), lastLine);
    }

    private void GoOn(Situation from, Conversation conversation, HashSet<string> facts, Stage stage, string? answer)
    {
        if (conversation.Place is ConversationPlace place)
        {
            Reach(from.Scene, place.Part, facts, stage, from, answer);
            return;
        }

        StoryScene scene = story.Scenes[from.Scene];

        if (scene.Next is IReadOnlyList<SceneWay> ways)
        {
            BeginScene(ways.First(way => way.IsOpen(facts)).Scene, facts, from, answer);
        }
        else
        {
            endings.Add(scene.Ending!);
            from.IsBeforeEnd = true;
            BeginStory(story.FindFactsForNextStory(facts));
        }
    }

    private void BeginStory(IReadOnlyList<string> startingFacts)
    {
        if (beginnings.Add(string.Join(' ', startingFacts)))
        {
            BeginScene(story.FirstScene, new HashSet<string>(startingFacts, StringComparer.Ordinal), from: null, answer: null);
        }
    }

    private void BeginScene(string name, HashSet<string> facts, Situation? from, string? answer)
    {
        Conversation conversation = new(
            story.Scenes[name].Conversation, facts.Contains, fact => story.AddFact(facts, fact));
        Reach(name, conversation.Place!.Value.Part, facts, Stage.Empty, from, answer);
    }

    private void Reach(string scene, string part, HashSet<string> facts, Stage stage, Situation? from, string? answer)
    {
        partsSeen.Add((scene, part));
        string key = $"{scene}|{part}|{stage.Describe()}|{string.Join(' ', relevance.Find(scene, part).Where(facts.Contains))}";

        if (!situations.TryGetValue(key, out Situation? situation))
        {
            situation = new Situation(scene, part, facts, stage, from, answer);
            situations.Add(key, situation);
            untried.Push(situation);
        }

        if (from is not null)
        {
            situation.Before.Add(from);
        }
    }

    /// <summary>Lets everything happen that belongs to a line, and remembers who is missing.</summary>
    private Stage Perform(Situation situation, Stage before, StoryLine line, int index)
    {
        Stage stage = before.BeginLine();

        foreach (StageDirection direction in line.Directions)
        {
            if (direction.Enter is string enters && stage.Has(enters))
            {
                Report(situation, index, $"'{enters}' comes in, but is there already.");
            }
            else if (direction.Enter is not null && FindOccupant(stage, direction) is string occupant)
            {
                Report(situation, index, $"'{direction.Enter}' comes in where '{occupant}' stands. Use another place with 'at'.");
            }

            if (direction.FindMistake(stage) is string mistake)
            {
                Report(situation, index, mistake);
            }

            if (direction.Feels is null)
            {
                foreach (string name in ListPeople(direction).Where(name => !stage.Has(name)))
                {
                    Report(situation, index, $"A direction is about '{name}', who is not there.");
                }
            }
            else
            {
                RememberFeeling(situation, stage, direction.Who!, index);
            }

            stage = stage.After(direction, story.Cast);
        }

        if (line.Who is string who && !stage.Has(who))
        {
            Report(situation, index, $"'{who}' speaks, but is not there. Let them come in with 'enter' first.");
        }

        if (story.HasPlaces && stage.Place is null)
        {
            Report(situation, index, "There is no place yet. Let the first line of the scene begin with 'changePlace'.");
        }

        return stage;
    }

    /// <summary>Lists who has to be there for a direction, beside who comes in.</summary>
    private static IEnumerable<string> ListPeople(StageDirection direction)
    {
        return [.. new[] { direction.Leave, direction.Who, direction.LookAt }.OfType<string>(), .. direction.ListPeople().Select(person => person.Value).OfType<string>()];
    }

    /// <summary>
    /// A line can be read with different people around. Whoever is not there feels nothing, which does no harm. Only a feeling of somebody who is
    /// never there is a mistake.
    /// </summary>
    private void RememberFeeling(Situation situation, Stage stage, string person, int line)
    {
        string place = DescribePlace(situation, line, $"'{person}' feels something, but is never there.");

        if (stage.Has(person))
        {
            feelingsOfSomebody.Add(place);
        }
        else
        {
            feelingsOfNobody.TryAdd(place, $"{place} {situation.DescribeWay()}");
        }
    }

    private string? FindOccupant(Stage stage, StageDirection direction)
    {
        StageSpot? spot = direction.At ?? story.Cast.GetValueOrDefault(direction.Enter!)?.Stands;
        return spot is null ? null : stage.People.Where(person => person.Spot == spot).Select(person => person.Name).FirstOrDefault();
    }

    private void Report(Situation situation, int line, string problem)
    {
        // The same line can be wrong on many ways, and one of them is enough to find the mistake.
        string place = DescribePlace(situation, line, problem);
        stageMistakes.TryAdd(place, $"{place} {situation.DescribeWay()}");
    }

    private static string DescribePlace(Situation situation, int line, string problem)
    {
        return $"{situation.Scene}: parts.{situation.Part}.lines[{line}]: {problem}";
    }

    /// <summary>Goes backwards from the ends. What this never meets leads nowhere.</summary>
    private IEnumerable<string> FindStuck()
    {
        HashSet<Situation> leadingToAnEnd = [.. situations.Values.Where(situation => situation.IsBeforeEnd)];
        Stack<Situation> waiting = new(leadingToAnEnd);

        while (waiting.TryPop(out Situation? situation))
        {
            foreach (Situation before in situation.Before.Where(leadingToAnEnd.Add))
            {
                waiting.Push(before);
            }
        }

        return situations.Values
            .Where(situation => !leadingToAnEnd.Contains(situation))
            .DistinctBy(situation => (situation.Scene, situation.Part))
            .Select(situation => $"{situation.Scene}: parts.{situation.Part}: From here the story never ends. {situation.DescribeWay()}");
    }

    private IEnumerable<string> FindUnreached()
    {
        foreach ((string name, StoryScene scene) in story.Scenes)
        {
            foreach ((string partName, ConversationPart part) in scene.Conversation.Parts)
            {
                if (!partsSeen.Contains((name, partName)))
                {
                    yield return $"{name}: parts.{partName}: No way leads here, so nobody ever reads it.";
                    continue;
                }

                for (int choice = 0; choice < (part.Choices?.Count ?? 0); choice++)
                {
                    if (!choicesSeen.Contains((name, partName, choice)))
                    {
                        yield return $"{name}: parts.{partName}.choices[{choice}]: This choice is never open, whatever happened before.";
                    }
                }
            }

            if (scene.Ending is string ending && !endings.Contains(ending))
            {
                yield return $"{name}: The ending '{ending}' cannot be reached.";
            }
        }
    }

    /// <summary>A part of a scene, with the people and facts there when it begins.</summary>
    private sealed class Situation(string scene, string part, HashSet<string> facts, Stage stage, Situation? from, string? answer)
    {
        public string Scene { get; } = scene;

        public string Part { get; } = part;

        /// <summary>The facts when the part has begun, with those that it sets.</summary>
        public HashSet<string> Facts { get; } = facts;

        public Stage Stage { get; } = stage;

        /// <summary>All situations that lead here.</summary>
        public List<Situation> Before { get; } = [];

        /// <summary>True when the story can be over after this part.</summary>
        public bool IsBeforeEnd { get; set; }

        /// <summary>Says which choices lead here, so that the mistake can be seen in the game.</summary>
        public string DescribeWay()
        {
            List<string> answers = [];

            for (Situation? situation = this; situation is not null; situation = situation.CameFrom)
            {
                if (situation.Answer is not null)
                {
                    answers.Add($"\"{situation.Answer}\"");
                }
            }

            answers.Reverse();
            return answers.Count == 0 ? "It happens without any choice." : $"It happens after choosing {string.Join(", then ", answers)}.";
        }

        private Situation? CameFrom { get; } = from;

        private string? Answer { get; } = answer;
    }
}
