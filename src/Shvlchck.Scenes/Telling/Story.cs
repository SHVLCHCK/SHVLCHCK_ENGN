// 261230_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>
/// Everything that can happen in a story: all scenes, who is in them, and the rules. It never changes. <see cref="StoryProgress"/> is one
/// player's way through it.
/// </summary>
public sealed class Story
{
    private readonly StorySettings settings;

    /// <summary>
    /// Makes a story out of scenes that are already there, such as in a test. It checks nothing. A game uses
    /// <see cref="Load(GameData, string, StorySettings)"/>.
    /// </summary>
    /// <param name="scenes">All scenes. The story begins with the first one.</param>
    /// <param name="settings">What the story has to know about the game.</param>
    /// <exception cref="ArgumentException">Thrown when there is no scene, or when two have the same name.</exception>
    public Story(IReadOnlyList<StoryScene> scenes, StorySettings settings)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        ArgumentNullException.ThrowIfNull(settings);

        if (scenes.Count == 0)
        {
            throw new ArgumentException("A story needs at least one scene.", nameof(scenes));
        }

        this.settings = settings;
        FirstScene = scenes[0].Name;
        Scenes = scenes.ToDictionary(scene => scene.Name, StringComparer.Ordinal);
    }

    /// <summary>Gets the name of the scene where the story begins.</summary>
    public string FirstScene { get; }

    /// <summary>Gets all scenes by their names, which are their files.</summary>
    public IReadOnlyDictionary<string, StoryScene> Scenes { get; }

    /// <summary>Gets everybody who can speak and be on the stage.</summary>
    public IReadOnlyDictionary<string, SceneCastMember> Cast => settings.Cast;

    /// <summary>Gets the names of all endings, in the order of the scenes.</summary>
    public IReadOnlyList<string> Endings => [.. Scenes.Values.Select(scene => scene.Ending).OfType<string>().Distinct(StringComparer.Ordinal)];

    /// <summary>Gets all facts that can ever be set: by a part of a scene, by a rule, by the game, or by the story before.</summary>
    public IReadOnlySet<string> Facts => FindFacts();

    internal IReadOnlyList<StoryRule> Rules => settings.Rules;

    /// <summary>Whether scenes change the place, so that each has to begin with one.</summary>
    internal bool HasPlaces => settings.Places is not null;

    /// <summary>
    /// Reads all scenes of a story and reports what is wrong in them: ways that lead nowhere, unknown names, facts that nothing sets, and texts
    /// that do not fit. Let a test use <see cref="StoryExplorer"/> too, which finds what depends on the way to a line.
    /// </summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the list of all scenes, such as <c>story.json</c>.</param>
    /// <param name="settings">What the story has to know about the game.</param>
    /// <returns>The story.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake. The message lists all mistakes of a file.</exception>
    public static Story Load(GameData data, string fileName, StorySettings settings)
    {
        return Load(data, fileName, settings, SceneFormat.Usual);
    }

    /// <summary>Reads all scenes of a story with directions of your own. Otherwise it is like the other method with this name.</summary>
    /// <typeparam name="TDirection">Your directions.</typeparam>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the list of all scenes, such as <c>story.json</c>.</param>
    /// <param name="settings">What the story has to know about the game.</param>
    /// <param name="format">The format of the scenes, from <see cref="SceneFormat.Create"/>.</param>
    /// <returns>The story.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake. The message lists all mistakes of a file.</exception>
    public static Story Load<TDirection>(GameData data, string fileName, StorySettings settings, DataFormat<SceneFile<TDirection>> format)
        where TDirection : StageDirection
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(format);

        if (settings.Looks.Count == 0)
        {
            throw new ArgumentException("The settings need at least one look in 'Looks', to check that every text fits.", nameof(settings));
        }

        return data.ReadChecked(() =>
        {
            StoryFile file = data.Read(fileName, StoryFile.Format);

            if (file.Scenes.Count == 0 || file.Scenes.Distinct(StringComparer.Ordinal).Count() != file.Scenes.Count)
            {
                throw new ShvlchckException(
                    SceneErrorCodes.WrongScene, $"{fileName}: 'scenes' needs at least one scene, and each one only once. Correct the list.");
            }

            Story story = new([.. file.Scenes.Select(name => StoryScene.Create(name, data.Read(name, format), settings.Cast))], settings);
            story.ThrowIfWrong(data, fileName);
            return story;
        });
    }

    /// <summary>Gives the facts that the next story begins with, after this one is over.</summary>
    /// <param name="facts">All facts at the end of a story, from <see cref="StoryProgress.Facts"/>.</param>
    /// <returns>The facts for <see cref="StoryProgress.Begin"/>, in a fixed order. It is empty when nothing is left behind.</returns>
    public IReadOnlyList<string> FindFactsForNextStory(IEnumerable<string> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return settings.FindFactForNextStory is Func<string, string?> find
            ? [.. facts.Select(find).OfType<string>().Order(StringComparer.Ordinal)]
            : [];
    }

    /// <summary>Says whether a fact of this story matters for the next one.</summary>
    internal bool IsForNextStory(string fact)
    {
        return settings.FindFactForNextStory?.Invoke(fact) is not null;
    }

    /// <summary>Makes the facts of a story that begins, together with those that follow from them by the rules.</summary>
    internal HashSet<string> CreateFacts(IEnumerable<string> startingFacts)
    {
        HashSet<string> facts = new(startingFacts, StringComparer.Ordinal);
        ApplyRules(facts);
        return facts;
    }

    /// <summary>Sets a fact, together with those that follow from it by the rules.</summary>
    internal void AddFact(HashSet<string> facts, string fact)
    {
        if (facts.Add(fact))
        {
            ApplyRules(facts);
        }
    }

    private void ApplyRules(HashSet<string> facts)
    {
        // The fact of one rule can be what another one waits for.
        while (Rules.FirstOrDefault(rule => !facts.Contains(rule.Sets) && rule.IsFulfilled(facts)) is StoryRule fulfilled)
        {
            facts.Add(fulfilled.Sets);
        }
    }

    private HashSet<string> FindFacts()
    {
        HashSet<string> facts = [.. settings.Rules.Select(rule => rule.Sets), .. settings.StartingFacts];
        facts.UnionWith(Scenes.Values.SelectMany(scene => scene.Conversation.Parts.Values).SelectMany(part => part.Sets ?? []));
        facts.UnionWith(FindFactsForNextStory([.. facts]));
        return facts;
    }

    private void ThrowIfWrong(GameData data, string fileName)
    {
        Dictionary<string, ConversationFile> conversations = Scenes.ToDictionary(
            scene => scene.Key, scene => scene.Value.Conversation, StringComparer.Ordinal);
        HashSet<string> facts = FindFacts();

        // The choices have to fit in every look.
        foreach (SceneLook look in settings.Looks)
        {
            ConversationFile.ThrowIfWrong(data, conversations, look.Box, facts);
        }

        new SceneCheck(data, this, fileName, settings, facts).ThrowIfWrong();
    }
}
