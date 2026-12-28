// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>
/// One scene of a story: who says what, who comes and goes, what can be answered, and where the story goes on. It comes from a file such
/// as <c>story/first-jar.json</c>.
/// </summary>
/// <remarks>
/// The parts, choices and facts are those of conversations, and <see cref="StoryScene"/> makes one out of each scene. So the same mistakes are
/// found in both. Nothing in a file calculates. What needs more than facts is a <see cref="StoryRule"/> in C#.
/// </remarks>
/// <typeparam name="TDirection">What can happen on the stage: <see cref="StageDirection"/>, or a record of your own that inherits it.</typeparam>
public sealed record SceneFile<TDirection>
    where TDirection : StageDirection
{
    /// <summary>Gets the name of the scene, for the saved game.</summary>
    [DataValue("The name of the scene, for the saved game.")]
    public required string Title { get; init; }

    /// <summary>
    /// Gets where the scene can begin. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'.
    /// </summary>
    [DataValue("Where the scene can begin. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'.")]
    public required IReadOnlyList<ConversationWay> Beginnings { get; init; }

    /// <summary>
    /// Gets the parts of the scene, by names of your own, such as 'hello'. A name has only lowercase letters, digits and hyphens. 'end' is
    /// no part, but the end of the scene.
    /// </summary>
    [DataValue(
        "The parts of the scene, by names of your own, such as 'hello'. A name has only lowercase letters, digits and hyphens. 'end' is no "
            + "part, but the end of the scene.")]
    public required IReadOnlyDictionary<string, ScenePart<TDirection>> Parts { get; init; }

    /// <summary>
    /// Gets the scene that follows. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'. A scene has
    /// either this or 'ending'.
    /// </summary>
    [DataValue(
        "The scene that follows. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'. A scene has "
            + "either this or 'ending'.")]
    public IReadOnlyList<SceneWay>? Next { get; init; }

    /// <summary>Gets the name of the ending, when the story is over after this scene. A scene has either this or 'next'.</summary>
    [DataValue(
        "The name of the ending, when the story is over after this scene. A scene has either this or 'next'.",
        Pattern = SceneFormat.NamePattern,
        PatternMeaning = SceneFormat.NamePatternMeaning)]
    public string? Ending { get; init; }
}

/// <summary>A way to another scene. Facts can close it.</summary>
public sealed record SceneWay
{
    /// <summary>Gets the facts that must all be set for this way to be open.</summary>
    [DataValue(
        "The facts that must all be set for this way to be open.",
        Pattern = SceneFormat.NamePattern,
        PatternMeaning = SceneFormat.NamePatternMeaning)]
    public IReadOnlyList<string>? Needs { get; init; }

    /// <summary>Gets the facts that close this way. It is open while none of them is set.</summary>
    [DataValue(
        "The facts that close this way. It is open while none of them is set.",
        Pattern = SceneFormat.NamePattern,
        PatternMeaning = SceneFormat.NamePatternMeaning)]
    public IReadOnlyList<string>? Unless { get; init; }

    /// <summary>Gets the file of the scene. It has to be in the file with all scenes too.</summary>
    [DataValue("The file of the scene. It has to be in the file with all scenes too.", FileExtension = ".json")]
    public required string Scene { get; init; }

    /// <summary>Says whether the way is open whatever the facts are.</summary>
    internal bool IsOpenAlways()
    {
        return Needs is not { Count: > 0 } && Unless is not { Count: > 0 };
    }

    /// <summary>Says whether the way is open now.</summary>
    internal bool IsOpen(IReadOnlySet<string> facts)
    {
        return (Needs?.All(facts.Contains) ?? true) && !(Unless?.Any(facts.Contains) ?? false);
    }
}

/// <summary>A few lines that follow each other, and what comes after them.</summary>
/// <typeparam name="TDirection">What can happen on the stage.</typeparam>
public sealed record ScenePart<TDirection>
    where TDirection : StageDirection
{
    /// <summary>Gets the facts that are set as soon as this part begins.</summary>
    [DataValue(
        "The facts that are set as soon as this part begins.",
        Pattern = SceneFormat.NamePattern,
        PatternMeaning = SceneFormat.NamePatternMeaning)]
    public IReadOnlyList<string>? Sets { get; init; }

    /// <summary>Gets what is said, one line after the other.</summary>
    [DataValue("What is said, one line after the other.")]
    public required IReadOnlyList<SceneLine<TDirection>> Lines { get; init; }

    /// <summary>
    /// Gets what the player can choose after the last line: up to three choices. At least one has no 'needs' and no 'unless'. A part has
    /// exactly one of 'choices', 'goTo' and 'ways'.
    /// </summary>
    [DataValue(
        "What the player can choose after the last line: up to three choices. At least one has no 'needs' and no 'unless'. A part has "
            + "exactly one of 'choices', 'goTo' and 'ways'.")]
    public IReadOnlyList<ConversationChoice>? Choices { get; init; }

    /// <summary>
    /// Gets the name of the part that follows without a choice, or 'end' for the end of the scene. A part has exactly one of 'choices',
    /// 'goTo' and 'ways'.
    /// </summary>
    [DataValue(
        "The name of the part that follows without a choice, or 'end' for the end of the scene. A part has exactly one of 'choices', "
            + "'goTo' and 'ways'.")]
    public string? GoTo { get; init; }

    /// <summary>
    /// Gets where the scene goes on when facts decide it and not the player. The first one whose facts are right counts. The last one has
    /// no 'needs' and no 'unless'. A part has exactly one of 'choices', 'goTo' and 'ways'.
    /// </summary>
    [DataValue(
        "Where the scene goes on when facts decide it and not the player. The first one whose facts are right counts. The last one has no "
            + "'needs' and no 'unless'. A part has exactly one of 'choices', 'goTo' and 'ways'.")]
    public IReadOnlyList<ConversationWay>? Ways { get; init; }
}

/// <summary>What one person says, and what happens on the stage before it.</summary>
/// <typeparam name="TDirection">What can happen on the stage.</typeparam>
public sealed record SceneLine<TDirection>
    where TDirection : StageDirection
{
    /// <summary>Gets what happens on the stage before the line, one after the other.</summary>
    [DataValue("What happens on the stage before the line, one after the other.")]
    public IReadOnlyList<TDirection>? Before { get; init; }

    // The name of a person is also that of their voice, so the check command knows which words are said aloud.
    /// <summary>Gets who speaks, by the name in the cast. Without it, nobody speaks and the text only tells something.</summary>
    [DataValue("Who speaks, by the name in the cast. Without it, nobody speaks and the text only tells something.", IsVoiceName = true)]
    public string? Who { get; init; }

    // It has to stand after Who, because the check command takes the last name in a group.
    /// <summary>Gets another voice than the usual one of who speaks, by its name.</summary>
    [DataValue("Another voice than the usual one of who speaks, by its name.", IsVoiceName = true)]
    public string? Voice { get; init; }

    /// <summary>Gets how it is said, by the name of a feeling. The face shows it too. Without it, the voice is as usual.</summary>
    [DataValue("How it is said, by the name of a feeling. The face shows it too. Without it, the voice is as usual.")]
    public string? Feeling { get; init; }

    /// <summary>Gets the words. They have to fit into the box.</summary>
    [DataValue("The words. They have to fit into the box.", IsSpoken = true, Pattern = SceneFormat.TextPattern, PatternMeaning = SceneFormat.TextPatternMeaning)]
    public required string Says { get; init; }
}
