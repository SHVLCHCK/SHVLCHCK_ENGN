// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>Everything that the game reads from its data files, so that a key can read all of it again.</summary>
internal sealed record GameFiles(
    BattleSetup Battle,
    PointingFile Pointing,
    CameraFile Camera,
    LookFile Look,
    HudFile Hud,
    MenusFile Menus,
    PlanningFile Planning,
    WatchingFile Watching)
{
    /// <summary>Reads all files.</summary>
    /// <param name="data">The data of the game.</param>
    /// <param name="battleName">The file of the battle, or null for the first one in <c>battles.json</c>.</param>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static GameFiles Read(GameData data, string? battleName = null)
    {
        PiecesFile pieces = data.Read(PiecesFile.FileName, PiecesFile.Format);
        ThrowIfWrong(pieces);
        GroundFile grounds = data.Read(GroundFile.FileName, GroundFile.Format);
        LookFile look = data.Read(LookFile.FileName, LookFile.Format);
        ThrowIfColorsAreMissing(look, pieces, grounds);
        PlanningFile planning = data.Read(PlanningFile.FileName, PlanningFile.Format);
        ThrowIfWeightsAreMissing(planning, pieces);

        battleName ??= data.Read(BattlesFile.FileName, BattlesFile.Format).First;
        BattleFile battle = data.Read(battleName, BattleFile.Format);

        return new GameFiles(
            BattleReader.Read(battleName, battle, pieces, grounds),
            data.Read(PointingFile.FileName, PointingFile.Format),
            data.Read(CameraFile.FileName, CameraFile.Format),
            look,
            data.Read(HudFile.FileName, HudFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format),
            planning,
            data.Read(WatchingFile.FileName, WatchingFile.Format));
    }

    private static void ThrowIfWrong(PiecesFile pieces)
    {
        List<string> mistakes = [.. pieces.FindMistakes()];

        if (mistakes.Count > 0)
        {
            throw DataMistake.In(PiecesFile.FileName, mistakes);
        }
    }

    private static void ThrowIfWeightsAreMissing(PlanningFile planning, PiecesFile pieces)
    {
        List<string> mistakes =
            [.. pieces.Pieces.Keys.Except(planning.Pieces.Keys).Select(key => $"'pieces' has no entry for '{key}' of {PiecesFile.FileName}.")];

        if (mistakes.Count > 0)
        {
            throw DataMistake.In(PlanningFile.FileName, mistakes);
        }
    }

    private static void ThrowIfColorsAreMissing(LookFile look, PiecesFile pieces, GroundFile grounds)
    {
        List<string> mistakes =
        [
            .. grounds.Grounds.Keys.Except(look.Grounds.Keys).Select(key => $"'grounds' has no color for '{key}' of {GroundFile.FileName}."),
            .. pieces.Pieces.Keys.Except(look.Pieces.Keys).Select(key => $"'pieces' has no entry for '{key}' of {PiecesFile.FileName}."),
        ];

        if (mistakes.Count > 0)
        {
            throw DataMistake.In(LookFile.FileName, mistakes);
        }
    }
}
