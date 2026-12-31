// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Halls;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>hall.json</c>: what only the hall of the Landlord has. His health and his attacks are in the files for fights.</summary>
internal sealed record HallFile
{
    public const string FileName = "hall.json";

    public static DataFormat<HallFile> Format { get; } = new(
        "hall", version: 1, "The walls and the bell in the hall of the Landlord.", GameJson.Default.HallFile);

    [DataValue("How the walls at the left and at the right move. They push everybody along and hurt nobody.")]
    public required PushingWallSettings Walls { get; init; }

    [DataValue("The bell in the middle. When she strikes it while he is near, he is dazed, and every blow counts.")]
    public required StruckBellSettings Bell { get; init; }

    [DataValue("How many bricks fall out of his pockets when he is beaten.", Minimum = 0, Maximum = 200)]
    public required int Bricks { get; init; }
}
