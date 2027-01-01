// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;

namespace Shvlchck.Quests;

/// <summary>
/// The quests of a game, from <c>quests.json</c>. A quest is a list of steps, each with the facts that finish it. Load it once, and let
/// <see cref="QuestLog"/> follow it.
/// </summary>
/// <remarks>The format is <c>schemas/quests.schema.json</c>.</remarks>
public sealed class QuestsFile
{
    internal const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    internal const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words, such as the-feast";
    internal const string TextPattern = @"\S";
    internal const string TextPatternMeaning = "text that is not blank";

    private readonly byte[] contents;

    private QuestsFile(QuestsFileContents file, byte[] contents, string fileName)
    {
        this.contents = contents;
        FileName = fileName;
        Quests = file.Quests;
    }

    /// <summary>Gets the name of the file, for messages.</summary>
    public string FileName { get; }

    /// <summary>Gets the quests, in the order of the file.</summary>
    public IReadOnlyList<QuestEntry> Quests { get; }

    /// <summary>Gives the fact that is set when a quest is finished, which is <c>finished-</c> and its name.</summary>
    /// <param name="quest">The name of the quest.</param>
    /// <returns>The fact.</returns>
    public static string GetFinishedFact(string quest)
    {
        return "finished-" + quest;
    }

    /// <summary>Gives the fact that is set when a quest failed, which is <c>failed-</c> and its name.</summary>
    /// <param name="quest">The name of the quest.</param>
    /// <returns>The fact.</returns>
    public static string GetFailedFact(string quest)
    {
        return "failed-" + quest;
    }

    /// <summary>Reads the file and finds the mistakes that no schema can find.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>quests.json</c>.</param>
    /// <returns>The quests.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns.
    /// </exception>
    public static QuestsFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            QuestsFileContents file = data.Read(fileName, QuestsFileContents.Format);
            QuestsFile rules = new(file, data.ReadBytes(fileName), fileName);
            string[] mistakes = [.. rules.FindWrongEntries()];

            return mistakes.Length == 0
                ? rules
                : throw new ShvlchckException(QuestsErrorCodes.WrongQuests, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>
    /// Gives how the steps of the quests set facts, so that a check of what a player can reach knows it: <c>finished-</c> and the name of
    /// each quest once its steps can be done, and <c>failed-</c> and its name for each way to fail.
    /// </summary>
    /// <returns>The ways.</returns>
    public IReadOnlyList<FactRule> ListFactRules()
    {
        List<FactRule> ways = [];

        foreach (QuestEntry quest in Quests)
        {
            List<string> needed = [];

            for (int index = 0; index < quest.Steps.Count; index++)
            {
                if (quest.Steps[index].DoneWith is IReadOnlyList<string> all)
                {
                    needed.AddRange(all);
                    continue;
                }

                // One of several facts is enough, so each of them leads to a fact of the step's own.
                string done = $"{GetFinishedFact(quest.Id)}-step-{index + 1}";
                ways.AddRange(quest.Steps[index].DoneWithOneOf!.Select(fact => new FactRule([fact], [done])));
                needed.Add(done);
            }

            ways.Add(new FactRule([.. needed.Distinct()], [GetFinishedFact(quest.Id)]));
            ways.AddRange((quest.FailsWith ?? []).Select(fact => new FactRule([fact], [GetFailedFact(quest.Id)])));
        }

        return ways;
    }

    /// <summary>
    /// Finds what keeps a quest from working: it never begins, a step can never be done, it can never fail although the file says how,
    /// or a sentence does not fit where it is shown.
    /// </summary>
    /// <param name="facts">Every fact that a player can reach, such as <c>Facts</c> of the check of the chests and doors.</param>
    /// <param name="findSentenceMistake">
    /// Says what is wrong with a sentence where the game shows it, or null when it fits, such as <c>QuestsMenu.FindMistake</c>. Without
    /// it, no sentence is looked at.
    /// </param>
    /// <returns>The mistakes, each with its file, line and column.</returns>
    public IReadOnlyList<string> FindMistakes(IReadOnlySet<string> facts, Func<string, string?>? findSentenceMistake = null)
    {
        ArgumentNullException.ThrowIfNull(facts);
        List<string> mistakes = [];

        for (int index = 0; index < Quests.Count; index++)
        {
            FindUnreachable(index, facts, mistakes);

            if (findSentenceMistake is not null)
            {
                FindUnfitting(index, findSentenceMistake, mistakes);
            }
        }

        return mistakes;
    }

    /// <summary>Stops with a message when <see cref="FindMistakes"/> finds something, such as when a game loads.</summary>
    /// <param name="facts">Every fact that a player can reach.</param>
    /// <param name="findSentenceMistake">Says what is wrong with a sentence, or null.</param>
    /// <exception cref="ShvlchckException">Thrown when there are mistakes. The message lists them.</exception>
    public void ThrowIfWrong(IReadOnlySet<string> facts, Func<string, string?>? findSentenceMistake = null)
    {
        IReadOnlyList<string> mistakes = FindMistakes(facts, findSentenceMistake);

        if (mistakes.Count > 0)
        {
            throw new ShvlchckException(QuestsErrorCodes.WrongQuests, string.Join(Environment.NewLine, mistakes));
        }
    }

    private static bool IsDoneWith(QuestStepEntry step, IReadOnlySet<string> facts)
    {
        return step.DoneWith?.All(facts.Contains) ?? step.DoneWithOneOf!.Any(facts.Contains);
    }

    private void FindUnreachable(int index, IReadOnlySet<string> facts, List<string> mistakes)
    {
        QuestEntry quest = Quests[index];
        bool begins = quest.BeginsWith?.All(facts.Contains) != false || quest.Steps.Any(step => IsDoneWith(step, facts));

        if (!begins)
        {
            string missing = quest.BeginsWith!.First(fact => !facts.Contains(fact));
            mistakes.Add(Describe($"quests[{index}].id", $"The quest '{quest.Id}' never begins: the fact '{missing}' never comes."));
        }

        for (int step = 0; step < quest.Steps.Count; step++)
        {
            if (!IsDoneWith(quest.Steps[step], facts))
            {
                string missing = quest.Steps[step].DoneWith is IReadOnlyList<string> all
                    ? string.Join("' and '", all.Where(fact => !facts.Contains(fact)))
                    : string.Join("' or '", quest.Steps[step].DoneWithOneOf!);
                mistakes.Add(Describe(
                    $"quests[{index}].steps[{step}].says",
                    $"Step {step + 1} of the quest '{quest.Id}' can never be done: the fact '{missing}' never comes."));
            }
        }

        foreach (string fact in (quest.FailsWith ?? []).Where(fact => !facts.Contains(fact)))
        {
            mistakes.Add(Describe(
                $"quests[{index}].id", $"The quest '{quest.Id}' says that it fails with '{fact}', which never comes."));
        }
    }

    private void FindUnfitting(int index, Func<string, string?> findSentenceMistake, List<string> mistakes)
    {
        QuestEntry quest = Quests[index];
        IEnumerable<(string Path, string Sentence)> sentences =
            quest.Steps.Select((step, number) => ($"quests[{index}].steps[{number}].says", step.Says))
                .Append(($"quests[{index}].finished", quest.Finished));

        if (quest.Failed is string failed)
        {
            sentences = sentences.Append(($"quests[{index}].failed", failed));
        }

        foreach ((string path, string sentence) in sentences)
        {
            if (findSentenceMistake(sentence) is string mistake)
            {
                mistakes.Add(Describe(path, mistake));
            }
        }
    }

    private IEnumerable<string> FindWrongEntries()
    {
        HashSet<string> ids = [];

        for (int index = 0; index < Quests.Count; index++)
        {
            QuestEntry quest = Quests[index];
            string path = $"quests[{index}].id";

            if (!IsPossibleName(quest.Id))
            {
                yield return Describe(path, $"A quest cannot have the name '{quest.Id}'. Use {NamePatternMeaning}.");
            }

            if (!ids.Add(quest.Id))
            {
                yield return Describe(path, $"There are two quests '{quest.Id}'. Give each its own name.");
            }

            if (quest.Steps.Count == 0)
            {
                yield return Describe(path, $"The quest '{quest.Id}' has no steps. Give it at least one.");
            }

            if (quest.FailsWith is { Count: > 0 } != quest.Failed is not null)
            {
                yield return Describe(path, $"The quest '{quest.Id}' needs both 'failsWith' and 'failed', or neither.");
            }

            for (int step = 0; step < quest.Steps.Count; step++)
            {
                if ((quest.Steps[step].DoneWith is { Count: > 0 }) == (quest.Steps[step].DoneWithOneOf is { Count: > 0 }))
                {
                    yield return Describe(
                        $"quests[{index}].steps[{step}].says", "A step needs facts in 'doneWith' or in 'doneWithOneOf', and not in both.");
                }
            }
        }
    }

    private static bool IsPossibleName(string name)
    {
        return !name.EndsWith('\n') && Regex.IsMatch(name, NamePattern);
    }

    private string Describe(string path, string message)
    {
        return $"{FileName}, {JsonPlaceFinder.FindValue(contents, path)}: {message}";
    }
}
