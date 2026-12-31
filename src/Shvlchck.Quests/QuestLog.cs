// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.SavedGames;

namespace Shvlchck.Quests;

/// <summary>
/// Follows the quests of a game through the facts of a <see cref="GameMemory"/>. It keeps nothing of its own beside them, so a loaded
/// saved game is where it was, and a game that gets new quests can load old saved games.
/// </summary>
/// <remarks>
/// A step can be done before it was reached, because players do things in another order. Then it is left out, and the first step that is
/// not done is the current one.
/// </remarks>
public sealed class QuestLog
{
    private static readonly IReadOnlyList<QuestNews> NoNews = [];

    private readonly QuestRules rules;
    private readonly GameMemory memory;
    private readonly QuestState[] quests;
    private int factCount;

    /// <summary>Looks at where the quests are in a memory. What happened before is not told again.</summary>
    /// <param name="rules">The quests.</param>
    /// <param name="memory">What the game remembers.</param>
    public QuestLog(QuestRules rules, GameMemory memory)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(memory);
        this.rules = rules;
        this.memory = memory;
        factCount = memory.Facts.Count;
        quests = [.. rules.Quests.Select(Follow)];

        // A quest that was found finished just now can finish a step of one before it.
        _ = Step();
    }

    /// <summary>Gets all quests, in the order of the file.</summary>
    public IReadOnlyList<QuestState> Quests => quests;

    /// <summary>
    /// Looks at the facts that were set since the last time, and says what is new. Call it in every step: without new facts it does
    /// nothing and makes no garbage.
    /// </summary>
    /// <returns>What happened, in the order of the quests. A step that was done sets the fact that finishes or fails its quest.</returns>
    public IReadOnlyList<QuestNews> Step()
    {
        // Facts are never taken away, so another number of them is the only way in which something can be new.
        if (memory.Facts.Count == factCount)
        {
            return NoNews;
        }

        List<QuestNews> news = [];

        // A quest can wait for another one, so look again until nothing changes.
        while (memory.Facts.Count != factCount)
        {
            factCount = memory.Facts.Count;

            for (int index = 0; index < quests.Length; index++)
            {
                QuestState before = quests[index];
                QuestState after = Follow(rules.Quests[index]);

                if (after != before)
                {
                    quests[index] = after;
                    news.Add(new QuestNews(Describe(before, after), after));
                }
            }
        }

        return news;
    }

    /// <summary>Writes every quest into a report on the game, with how far it is and what it says.</summary>
    /// <param name="state">The report.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.AddList("quests", quests, (item, quest) =>
        {
            item.Add("id", quest.Id);
            item.Add("status", quest.Status);
            item.Add("says", quest.Says);
        });
    }

    private static QuestNewsKind Describe(QuestState before, QuestState after)
    {
        return after.Status switch
        {
            QuestStatus.Finished => QuestNewsKind.Finished,
            QuestStatus.Failed => QuestNewsKind.Failed,
            _ => before.Status == QuestStatus.NotBegun ? QuestNewsKind.Began : QuestNewsKind.NewStep,
        };
    }

    private QuestState Follow(QuestEntry quest)
    {
        string finished = QuestRules.GetFinishedFact(quest.Id);
        string failed = QuestRules.GetFailedFact(quest.Id);

        if (memory.HasFact(finished))
        {
            return new QuestState(quest.Id, quest.Name, QuestStatus.Finished, quest.Finished);
        }

        if (memory.HasFact(failed))
        {
            return new QuestState(quest.Id, quest.Name, QuestStatus.Failed, quest.Failed ?? "");
        }

        bool[] isDone = [.. quest.Steps.Select(IsDone)];
        bool hasBegun = quest.BeginsWith?.All(memory.HasFact) != false || isDone.Contains(true);

        if (hasBegun && !isDone.Contains(false))
        {
            memory.AddFact(finished);
            return new QuestState(quest.Id, quest.Name, QuestStatus.Finished, quest.Finished);
        }

        if (quest.FailsWith?.Any(memory.HasFact) == true)
        {
            memory.AddFact(failed);
            return new QuestState(quest.Id, quest.Name, QuestStatus.Failed, quest.Failed!);
        }

        return hasBegun
            ? new QuestState(quest.Id, quest.Name, QuestStatus.Open, quest.Steps[Array.IndexOf(isDone, false)].Says)
            : new QuestState(quest.Id, quest.Name, QuestStatus.NotBegun, "");
    }

    private bool IsDone(QuestStepEntry step)
    {
        return step.DoneWith?.All(memory.HasFact) ?? step.DoneWithOneOf!.Any(memory.HasFact);
    }
}
