// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Tips;

/// <summary>The contents of <c>tips.json</c> in the data of a game.</summary>
internal sealed record TipsFile
{
    public static DataFormat<TipsFile> Format { get; } = new(
        "tips", version: 1, "Tips that each player sees only once.", TipsJson.Default.TipsFile);

    [DataValue("How long a tip stays when nobody closes it, in seconds. It counts as read then. With 0, it stays until somebody closes it.", Minimum = 0, Maximum = 600)]
    public required float SecondsToStay { get; init; }

    [DataValue("How long it is quiet after a tip before the next one can come, in seconds.", Minimum = 0, Maximum = 600)]
    public required float SecondsBetween { get; init; }

    [DataValue("The tips. When several are needed at once, the one that is first in this list shows first.")]
    public required IReadOnlyList<TipEntry> Tips { get; init; }
}

/// <summary>One tip.</summary>
internal sealed record TipEntry
{
    [DataValue("A name of your own, such as \"jump\". The game says with it that the tip is needed, and the player's file keeps it, so do not change it later.")]
    public required string Name { get; init; }

    [DataValue("What the player reads. Keep it to one short sentence.")]
    public required string Text { get; init; }
}

/// <summary>The contents of the player's file, which says what they have read.</summary>
internal sealed record ReadTipsFile
{
    public static DataFormat<ReadTipsFile> Format { get; } = new(
        "read-tips", version: 1, "Which tips a player has read.", TipsJson.Default.ReadTipsFile);

    [DataValue("Whether the player wants tips.")]
    public required bool AreOn { get; init; }

    [DataValue("The names of the tips that the player has read.")]
    public required IReadOnlyList<string> Read { get; init; }
}
