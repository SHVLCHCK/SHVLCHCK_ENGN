// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Music;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>
/// One scene of the story: who says what, who comes and goes, what can be answered, and where the story goes on. It comes from a file such
/// as <c>story/first-jar.json</c>.
/// </summary>
/// <remarks>
/// The parts, choices and facts are those of the engine's conversations, and <see cref="Telling.Story"/> makes one out of each scene. So the
/// engine finds the dead ends. Nothing in a file calculates. What needs more than facts is a <see cref="Telling.StoryRule"/> in C#.
/// </remarks>
internal sealed record SceneFile
{
    /// <summary>What a name of a fact or an ending looks like.</summary>
    public const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    public const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words, such as heard-the-first-jar";
    public const string TextPattern = @"\S";
    public const string TextPatternMeaning = "text that is not blank";

    public static DataFormat<SceneFile> Format { get; } = new(
        "scene", version: 1, "A scene of the story.", WellSpokenJson.Default.SceneFile);

    [DataValue("The name of the scene, for the saved game.")]
    public required string Title { get; init; }

    [DataValue("Where the scene can begin. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'.")]
    public required IReadOnlyList<ConversationWay> Beginnings { get; init; }

    [DataValue(
        "The parts of the scene, by names of your own, such as 'hello'. A name has only lowercase letters, digits and hyphens. 'end' is no "
            + "part, but the end of the scene.")]
    public required IReadOnlyDictionary<string, ScenePart> Parts { get; init; }

    [DataValue(
        "The scene that follows. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'. A scene has "
            + "either this or 'ending'.")]
    public IReadOnlyList<SceneWay>? Next { get; init; }

    [DataValue(
        "The name of the ending, when the story is over after this scene. A scene has either this or 'next'.",
        Pattern = NamePattern,
        PatternMeaning = NamePatternMeaning)]
    public string? Ending { get; init; }
}

/// <summary>A way to another scene. Facts can close it.</summary>
internal sealed record SceneWay
{
    [DataValue(
        "The facts that must all be set for this way to be open.",
        Pattern = SceneFile.NamePattern,
        PatternMeaning = SceneFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Needs { get; init; }

    [DataValue(
        "The facts that close this way. It is open while none of them is set.",
        Pattern = SceneFile.NamePattern,
        PatternMeaning = SceneFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Unless { get; init; }

    [DataValue("The file of the scene. It has to be in the list in story.json too.", FileExtension = ".json")]
    public required string Scene { get; init; }

    /// <summary>Says whether the way is open whatever the facts are.</summary>
    public bool IsOpenAlways()
    {
        return Needs is not { Count: > 0 } && Unless is not { Count: > 0 };
    }

    public bool IsOpen(IReadOnlySet<string> facts)
    {
        return (Needs?.All(facts.Contains) ?? true) && !(Unless?.Any(facts.Contains) ?? false);
    }
}

/// <summary>A few lines that follow each other, and what comes after them.</summary>
internal sealed record ScenePart
{
    [DataValue(
        "The facts that are set as soon as this part begins.",
        Pattern = SceneFile.NamePattern,
        PatternMeaning = SceneFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Sets { get; init; }

    [DataValue("What is said, one line after the other.")]
    public required IReadOnlyList<SceneLine> Lines { get; init; }

    [DataValue(
        "What the player can choose after the last line: up to three choices. At least one has no 'needs' and no 'unless'. A part has "
            + "exactly one of 'choices', 'goTo' and 'ways'.")]
    public IReadOnlyList<ConversationChoice>? Choices { get; init; }

    [DataValue(
        "The name of the part that follows without a choice, or 'end' for the end of the scene. A part has exactly one of 'choices', "
            + "'goTo' and 'ways'.")]
    public string? GoTo { get; init; }

    [DataValue(
        "Where the scene goes on when facts decide it and not the player. The first one whose facts are right counts. The last one has no "
            + "'needs' and no 'unless'. A part has exactly one of 'choices', 'goTo' and 'ways'.")]
    public IReadOnlyList<ConversationWay>? Ways { get; init; }
}

/// <summary>What one person says, and what happens on the stage before it.</summary>
internal sealed record SceneLine
{
    [DataValue("What happens on the stage before the line, one after the other.")]
    public IReadOnlyList<StageDirection>? Before { get; init; }

    // The name of a person is also that of their voice, so the check command knows which words are said aloud.
    [DataValue("Who speaks, by the name in cast.json. Without it, nobody speaks and the text only tells something.", IsVoiceName = true)]
    public string? Who { get; init; }

    // It has to stand after Who, because the check command takes the last name in a group.
    [DataValue("Another voice than the usual one of who speaks, by its name in voices/voices.json.", IsVoiceName = true)]
    public string? Voice { get; init; }

    [DataValue("How it is said, by the name in voices/feelings.json. The face shows it too. Without it, the voice is as usual.")]
    public string? Feeling { get; init; }

    [DataValue("The words. They have to fit into the box.", IsSpoken = true, Pattern = SceneFile.TextPattern, PatternMeaning = SceneFile.TextPatternMeaning)]
    public required string Says { get; init; }
}

/// <summary>
/// Something that happens on the stage between two lines. It has exactly one of <see cref="Enter"/>, <see cref="Leave"/>,
/// <see cref="LookAt"/>, <see cref="Feels"/>, <see cref="ChangePlace"/>, <see cref="Open"/>, <see cref="Seal"/>, <see cref="Wait"/>,
/// <see cref="PlaySound"/> and <see cref="PlayStinger"/>.
/// </summary>
internal sealed record StageDirection
{
    [DataValue("Who comes in, by the name in cast.json.")]
    public string? Enter { get; init; }

    [DataValue("Where somebody who comes in stands. Only with 'enter'. Without it, they stand where cast.json says.")]
    public StageSpot? At { get; init; }

    [DataValue("Who goes away.")]
    public string? Leave { get; init; }

    [DataValue("Who looks at somebody or feels something. Only with 'lookAt' or 'feels', and needed there.")]
    public string? Who { get; init; }

    [DataValue("At whom they look, until the next line begins. Without a direction, everybody looks at whoever speaks.")]
    public string? LookAt { get; init; }

    [DataValue(
        "What their face shows, by the name in faces.json, until the next line begins and a moment longer. The voice stays as it is. The "
            + "feeling of a line shows on the face of who speaks without a direction.")]
    public string? Feels { get; init; }

    [DataValue("The place that is seen from now on, by the name in places.json. Everybody who is there comes along.")]
    public string? ChangePlace { get; init; }

    [DataValue(
        "The jar that is opened now, by the name in cast.json. The player pulls its wax off, or holds the button for reading. A jar that opens "
            + "by itself in cast.json needs nobody. An open jar breaks when it leaves.")]
    public string? Open { get; init; }

    [DataValue("The open jar that is closed again, by the name in cast.json.")]
    public string? Seal { get; init; }

    [DataValue("How long nothing else happens, in seconds. The button ends it.", Minimum = 0.05, Maximum = 10)]
    public float? Wait { get; init; }

    [DataValue("The sound that is heard, by the name in sounds.json.")]
    public string? PlaySound { get; init; }

    [DataValue("A short tune of the song, such as when the water comes back.")]
    public SongStinger? PlayStinger { get; init; }

    /// <summary>Counts how many things happen, which must be one.</summary>
    public int CountVerbs()
    {
        return new object?[] { Enter, Leave, LookAt, Feels, ChangePlace, Open, Seal, Wait, PlaySound, PlayStinger }.Count(verb => verb is not null);
    }
}
