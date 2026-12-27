// 261226_code
// 261226_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>
/// The contents of a file in <c>conversations/</c>. It only asks whether facts are set, and sets facts. Whatever needs more than that
/// is done in C#, which can set a fact for the conversation to ask for.
/// </summary>
internal sealed record ConversationFile
{
    /// <summary>What a way says when it leads out of the conversation. No part can have this name.</summary>
    public const string End = "end";

    /// <summary>The most choices that a player gets at once.</summary>
    public const int MostChoices = 3;

    /// <summary>The names of the properties, for finding the place of a mistake.</summary>
    public const string BeginningsPath = "beginnings";
    public const string PartsPath = "parts";

    internal const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    internal const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words, such as met-the-baker";
    internal const string TextPattern = @"\S";
    internal const string TextPatternMeaning = "text that is not blank";

    public static DataFormat<ConversationFile> Format { get; } = new(
        "conversation", version: 1, "What somebody says, and what the player can answer.", TalkingJson.Default.ConversationFile);

    [DataValue("Where the conversation can begin. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'.")]
    public required IReadOnlyList<ConversationWay> Beginnings { get; init; }

    [DataValue(
        "The parts of the conversation, by names of your own, such as 'hello'. A name has only lowercase letters, digits and hyphens. "
            + "'end' is no part, but where a conversation is over.")]
    public required IReadOnlyDictionary<string, ConversationPart> Parts { get; init; }
}

/// <summary>A way to a part of a conversation.</summary>
internal record ConversationWay
{
    [DataValue(
        "The facts that must all be set for this way to be open.",
        Pattern = ConversationFile.NamePattern,
        PatternMeaning = ConversationFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Needs { get; init; }

    [DataValue(
        "The facts that close this way. It is open while none of them is set.",
        Pattern = ConversationFile.NamePattern,
        PatternMeaning = ConversationFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Unless { get; init; }

    [DataValue("The name of the part that comes next, or 'end' to stop talking.")]
    public required string GoTo { get; init; }

    /// <summary>Says whether the way is open whatever the facts are.</summary>
    public bool IsOpenAlways()
    {
        return Needs is not { Count: > 0 } && Unless is not { Count: > 0 };
    }

    /// <summary>Says whether the way is open now.</summary>
    /// <param name="hasFact">Says whether a fact is set.</param>
    public bool IsOpen(Func<string, bool> hasFact)
    {
        return (Needs?.All(hasFact) ?? true) && !(Unless?.Any(hasFact) ?? false);
    }
}

/// <summary>Something that the player can answer.</summary>
internal sealed record ConversationChoice : ConversationWay
{
    [DataValue(
        "The answer. It has to fit in one line.", Pattern = ConversationFile.TextPattern, PatternMeaning = ConversationFile.TextPatternMeaning)]
    public required string Text { get; init; }
}

/// <summary>A few lines that follow each other, and what comes after them.</summary>
internal sealed record ConversationPart
{
    [DataValue(
        "The facts that are set as soon as this part begins.",
        Pattern = ConversationFile.NamePattern,
        PatternMeaning = ConversationFile.NamePatternMeaning)]
    public IReadOnlyList<string>? Sets { get; init; }

    [DataValue("What is said, one line after the other.")]
    public required IReadOnlyList<ConversationLine> Lines { get; init; }

    [DataValue(
        "What the player can answer after the last line: up to three choices. At least one has no 'needs' and no 'unless'. A part has either "
            + "this or 'goTo'.")]
    public IReadOnlyList<ConversationChoice>? Choices { get; init; }

    [DataValue("The name of the part that follows without a choice, or 'end' to stop talking. A part has either this or 'choices'.")]
    public string? GoTo { get; init; }
}

/// <summary>What one person says without a pause for the player.</summary>
internal sealed record ConversationLine
{
    [DataValue(
        "The name of who speaks, as the player sees it. Without it, nobody speaks and the text only tells something.",
        Pattern = ConversationFile.TextPattern,
        PatternMeaning = ConversationFile.TextPatternMeaning)]
    public string? Who { get; init; }

    [DataValue(
        "The words. A text that is longer than the box scrolls on when the player presses the button.",
        Pattern = ConversationFile.TextPattern,
        PatternMeaning = ConversationFile.TextPatternMeaning)]
    public required string Says { get; init; }
}

/// <summary>The code that .NET generates for reading conversations.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ConversationFile))]
internal sealed partial class TalkingJson : JsonSerializerContext;
