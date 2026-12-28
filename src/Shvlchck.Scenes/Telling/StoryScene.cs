// 261228_code
// 261228_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Scenes;

/// <summary>What one person says, and what happens on the stage before it.</summary>
/// <param name="Who">Who speaks, by the name in the cast, or null when the text only tells something.</param>
/// <param name="Says">The words.</param>
public sealed record StoryLine(string? Who, string Says)
{
    /// <summary>Gets the voice, when it is another one than that of who speaks.</summary>
    public string? Voice { get; init; }

    /// <summary>Gets how it is said, by the name of the feeling, or null.</summary>
    public string? Feeling { get; init; }

    /// <summary>
    /// Gets what happens before the words, one after the other. With directions of your own, each of them is one, so look for it with
    /// <c>direction is MyDirection { Open: string jar }</c>.
    /// </summary>
    public IReadOnlyList<StageDirection> Directions { get; init; } = [];
}

/// <summary>A scene of a <see cref="Story"/>, whatever directions its file has.</summary>
public sealed class StoryScene
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<StoryLine>> lines;

    private StoryScene(string name, string title, ConversationFile conversation, IReadOnlyDictionary<string, IReadOnlyList<StoryLine>> lines)
    {
        Name = name;
        Title = title;
        Conversation = conversation;
        this.lines = lines;
    }

    /// <summary>Gets the name of the scene, which is its file, such as <c>story/first-jar.json</c>.</summary>
    public string Name { get; }

    /// <summary>Gets the title for a saved game.</summary>
    public string Title { get; }

    /// <summary>Gets the scene as a conversation, with the same parts, choices and facts, and with the names that the player reads.</summary>
    public ConversationFile Conversation { get; }

    /// <summary>Gets the ways to the scenes that follow, or null when the story is over after this one.</summary>
    public IReadOnlyList<SceneWay>? Next { get; private init; }

    /// <summary>Gets the name of the ending, or null when another scene follows.</summary>
    public string? Ending { get; private init; }

    /// <summary>Makes a scene out of its file. <see cref="Story.Load(Shvlchck.Core.GameData, string, StorySettings)"/> does it for all scenes.</summary>
    /// <typeparam name="TDirection">The directions in the file.</typeparam>
    /// <param name="name">The name of the scene.</param>
    /// <param name="file">What the file says.</param>
    /// <param name="cast">Everybody who can speak.</param>
    /// <returns>The scene.</returns>
    public static StoryScene Create<TDirection>(string name, SceneFile<TDirection> file, IReadOnlyDictionary<string, SceneCastMember> cast)
        where TDirection : StageDirection
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(cast);
        ConversationFile conversation = new()
        {
            Beginnings = file.Beginnings,
            Parts = file.Parts.ToDictionary(part => part.Key, part => CreatePart(part.Value, cast), StringComparer.Ordinal),
        };
        Dictionary<string, IReadOnlyList<StoryLine>> lines = file.Parts.ToDictionary(
            part => part.Key, part => (IReadOnlyList<StoryLine>)[.. part.Value.Lines.Select(CreateLine)], StringComparer.Ordinal);
        return new StoryScene(name, file.Title, conversation, lines) { Next = file.Next, Ending = file.Ending };
    }

    /// <summary>Gets the lines of a part, with everything that a conversation does not know about them.</summary>
    /// <param name="part">The name of the part.</param>
    /// <returns>The lines.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such part.</exception>
    public IReadOnlyList<StoryLine> GetLines(string part)
    {
        return lines.TryGetValue(part, out IReadOnlyList<StoryLine>? found)
            ? found
            : throw new ArgumentException($"The scene '{Name}' has no part '{part}'. These exist: {string.Join(", ", lines.Keys)}.", nameof(part));
    }

    private static StoryLine CreateLine<TDirection>(SceneLine<TDirection> line)
        where TDirection : StageDirection
    {
        return new StoryLine(line.Who, line.Says) { Voice = line.Voice, Feeling = line.Feeling, Directions = line.Before ?? [] };
    }

    private static ConversationPart CreatePart<TDirection>(ScenePart<TDirection> part, IReadOnlyDictionary<string, SceneCastMember> cast)
        where TDirection : StageDirection
    {
        return new ConversationPart
        {
            Sets = part.Sets,
            Lines = [.. part.Lines.Select(line => new ConversationLine { Who = FindName(line.Who, cast), Says = line.Says })],
            Choices = part.Choices,
            GoTo = part.GoTo,
            Ways = part.Ways,
        };
    }

    /// <summary>Gets the name that the player reads. An unknown one stays, because <see cref="SceneCheck"/> reports it.</summary>
    private static string? FindName(string? who, IReadOnlyDictionary<string, SceneCastMember> cast)
    {
        return who is not null && cast.TryGetValue(who, out SceneCastMember? member) ? member.Name : who;
    }
}
