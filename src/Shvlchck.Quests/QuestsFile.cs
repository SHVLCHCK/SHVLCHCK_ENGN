// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Quests;

/// <summary>The contents of <c>quests.json</c>, in which a game describes its quests.</summary>
internal sealed record QuestsFile
{
    public static DataFormat<QuestsFile> Format { get; } = new(
        "quests", version: 1, "The quests of a game, with their steps and sentences.", QuestsJson.Default.QuestsFile);

    [DataValue("The quests, in the order in which a list shows them.")]
    public required IReadOnlyList<QuestEntry> Quests { get; init; }
}
