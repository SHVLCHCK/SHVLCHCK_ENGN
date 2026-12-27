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
        ThrowIfWrong(PiecesFile.FileName, pieces.FindMistakes());
        BadgerFile badger = data.Read(BadgerFile.FileName, BadgerFile.Format);
        ThrowIfWrong(BadgerFile.FileName, badger.FindMistakes(pieces));
        (string Key, string File)[] everybody =
            [.. pieces.Pieces.Keys.Select(key => (key, PiecesFile.FileName)), (BadgerFile.Key, BadgerFile.FileName)];
        GroundFile grounds = data.Read(GroundFile.FileName, GroundFile.Format);
        LookFile look = data.Read(LookFile.FileName, LookFile.Format);
        ThrowIfColorsAreMissing(look, everybody, grounds);
        PlanningFile planning = data.Read(PlanningFile.FileName, PlanningFile.Format);
        ThrowIfWeightsAreMissing(planning, everybody);

        battleName ??= data.Read(BattlesFile.FileName, BattlesFile.Format).First;
        BattleFile battle = data.Read(battleName, BattleFile.Format);

        return new GameFiles(
            BattleReader.Read(battleName, battle, pieces, badger, grounds),
            data.Read(PointingFile.FileName, PointingFile.Format),
            data.Read(CameraFile.FileName, CameraFile.Format),
            look,
            data.Read(HudFile.FileName, HudFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format),
            planning,
            data.Read(WatchingFile.FileName, WatchingFile.Format));
    }

    private static void ThrowIfWrong(string fileName, IEnumerable<string> found)
    {
        List<string> mistakes = [.. found];

        if (mistakes.Count > 0)
        {
            throw DataMistake.In(fileName, mistakes);
        }
    }

    private static void ThrowIfWeightsAreMissing(PlanningFile planning, (string Key, string File)[] everybody)
    {
        ThrowIfWrong(PlanningFile.FileName, FindMissing(everybody, planning.Pieces.ContainsKey));
    }

    private static void ThrowIfColorsAreMissing(LookFile look, (string Key, string File)[] everybody, GroundFile grounds)
    {
        ThrowIfWrong(LookFile.FileName,
        [
            .. grounds.Grounds.Keys.Except(look.Grounds.Keys).Select(key => $"'grounds' has no color for '{key}' of {GroundFile.FileName}."),
            .. FindMissing(everybody, look.Pieces.ContainsKey),
        ]);
    }

    private static IEnumerable<string> FindMissing((string Key, string File)[] everybody, Func<string, bool> hasEntry)
    {
        return everybody.Where(piece => !hasEntry(piece.Key)).Select(piece => $"'pieces' has no entry for '{piece.Key}' of {piece.File}.");
    }
}
