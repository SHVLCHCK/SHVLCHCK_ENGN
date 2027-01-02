// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Quests;

/// <summary>The contents of <c>quests.json</c>, in which a game describes its quests.</summary>
internal sealed record QuestsFileContents
{
    public static DataFormat<QuestsFileContents> Format { get; } = new(
        "quests", version: 1, "The quests of a game, with their steps and sentences.", QuestsJson.Default.QuestsFileContents);

    [DataValue("The quests, in the order in which a list shows them.")]
    public required IReadOnlyList<QuestEntry> Quests { get; init; }
}
