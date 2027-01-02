// 270101_code
// 261230_documentation
namespace Shvlchck.Quests;

/// <summary>How far a quest is.</summary>
public enum QuestStatus
{
    /// <summary>Nobody has begun it, so the player does not know of it.</summary>
    NotBegun,

    /// <summary>It is being followed.</summary>
    Open,

    /// <summary>All steps are done. It stays finished.</summary>
    Finished,

    /// <summary>It can no longer be finished. It stays failed.</summary>
    Failed,
}

/// <summary>A quest as it is now.</summary>
/// <param name="Id">Its name in the file.</param>
/// <param name="Name">The name that the player sees.</param>
/// <param name="Status">How far it is.</param>
/// <param name="Says">The sentence of the current step, of the end or of the failure, and nothing for a quest that has not begun.</param>
public sealed record QuestState(string Id, string Name, QuestStatus Status, string Says);

/// <summary>What happened to a quest.</summary>
public enum QuestEventKind
{
    /// <summary>It began, and <see cref="QuestState.Says"/> says what to do.</summary>
    Began,

    /// <summary>A step was done, and there is a new one.</summary>
    NewStep,

    /// <summary>It is finished.</summary>
    Finished,

    /// <summary>It failed.</summary>
    Failed,
}

/// <summary>Something new about a quest, so that a game can show a line, or play a sound or a tune.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Quest">The quest as it is now.</param>
public sealed record QuestEvent(QuestEventKind Kind, QuestState Quest);
