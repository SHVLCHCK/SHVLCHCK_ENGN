// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.Travel;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>tunnels.json</c>: how a night goes on from room to room.</summary>
internal sealed record TunnelsFile
{
    public const string FileName = "tunnels.json";

    public static DataFormat<TunnelsFile> Format { get; } = new(
        "tunnels", version: 1, "How the tunnels are laid out each night.", GameJson.Default.TunnelsFile);

    [DataValue(
        "How many nights there are. Each has a number from 1 to this one, and the same number always gives the same night. The check of the tests goes "
            + "through all of them.",
        Minimum = 1,
        Maximum = 99999)]
    public required int Nights { get; init; }

    [DataValue("How the picture disappears and comes back between two rooms.")]
    public required FadeSettings Fade { get; init; }

    [DataValue("Which places a night has, and the ways between them. The kinds are those of the rooms.")]
    public required PlanRules Plan { get; init; }
}
