// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Quests;

/// <summary>One step of a quest.</summary>
public sealed record QuestStepEntry
{
    /// <summary>Gets the facts that all have to be set for the step to be done, or null when <see cref="DoneWithOneOf"/> is given.</summary>
    [DataValue(
        "The facts that all have to be set for the step to be done.", Pattern = QuestRules.NamePattern,
        PatternMeaning = QuestRules.NamePatternMeaning)]
    public IReadOnlyList<string>? DoneWith { get; init; }

    /// <summary>Gets the facts of which one is enough, or null when <see cref="DoneWith"/> is given.</summary>
    [DataValue(
        "Facts of which one is enough for the step to be done, such as for a choice. Give this or 'doneWith'.",
        Pattern = QuestRules.NamePattern, PatternMeaning = QuestRules.NamePatternMeaning)]
    public IReadOnlyList<string>? DoneWithOneOf { get; init; }

    /// <summary>Gets the sentence that says what to do now.</summary>
    [DataValue(
        "The sentence that says what to do in this step.", Pattern = QuestRules.TextPattern, PatternMeaning = QuestRules.TextPatternMeaning)]
    public required string Says { get; init; }
}

/// <summary>One quest: what begins it, its steps, and what it says at the end.</summary>
public sealed record QuestEntry
{
    /// <summary>Gets the name that the game and saved games use, such as <c>the-feast</c>.</summary>
    [DataValue(
        "A name of your own for the quest, such as 'the-feast'. When it is finished, the fact 'finished-' and this name is set.",
        Pattern = QuestRules.NamePattern, PatternMeaning = QuestRules.NamePatternMeaning)]
    public required string Id { get; init; }

    /// <summary>Gets the name that the player sees.</summary>
    [DataValue("The name that the player sees.", Pattern = QuestRules.TextPattern, PatternMeaning = QuestRules.TextPatternMeaning)]
    public required string Name { get; init; }

    /// <summary>Gets the facts that begin it, or null when it is open from the start.</summary>
    [DataValue(
        "The facts that all have to be set for the quest to begin. Without them it is open from the start. A finished step begins it too.",
        Pattern = QuestRules.NamePattern, PatternMeaning = QuestRules.NamePatternMeaning)]
    public IReadOnlyList<string>? BeginsWith { get; init; }

    /// <summary>Gets the steps, in the order in which a player is meant to do them.</summary>
    [DataValue("The steps, in the order in which a player is meant to do them.")]
    public required IReadOnlyList<QuestStepEntry> Steps { get; init; }

    /// <summary>Gets the facts of which any one makes the quest fail, or null when it cannot fail.</summary>
    [DataValue(
        "Facts of which any one makes the quest fail. It needs 'failed'.", Pattern = QuestRules.NamePattern,
        PatternMeaning = QuestRules.NamePatternMeaning)]
    public IReadOnlyList<string>? FailsWith { get; init; }

    /// <summary>Gets the sentence for a quest that failed, or null.</summary>
    [DataValue("The sentence for a quest that failed.", Pattern = QuestRules.TextPattern, PatternMeaning = QuestRules.TextPatternMeaning)]
    public string? Failed { get; init; }

    /// <summary>Gets the sentence for a finished quest.</summary>
    [DataValue("The sentence for a finished quest.", Pattern = QuestRules.TextPattern, PatternMeaning = QuestRules.TextPatternMeaning)]
    public required string Finished { get; init; }
}
