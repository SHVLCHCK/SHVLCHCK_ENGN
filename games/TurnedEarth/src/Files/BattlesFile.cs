// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of <c>battles.json</c>: which battles there are.</summary>
internal sealed record BattlesFile
{
    public const string FileName = "battles.json";

    public static DataFormat<BattlesFile> Format { get; } = new(
        "battles", version: 2, "The battles of the game.", TurnedEarthJson.Default.BattlesFile);

    [DataValue("The file of the battle with which the game begins.", FileExtension = ".json")]
    public required string First { get; init; }

    [DataValue("The file of the battle that a development key begins, to try the badger. No player ever sees it.", FileExtension = ".json")]
    public required string Badger { get; init; }
}
