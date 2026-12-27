// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>Everything that the game reads from its data files, so that a key can read all of it again.</summary>
internal sealed record GameFiles(
    BattleSetup Battle, PointingFile Pointing, CameraFile Camera, LookFile Look, HudFile Hud, MenusFile Menus)
{
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static GameFiles Read(GameData data)
    {
        PiecesFile pieces = data.Read(PiecesFile.FileName, PiecesFile.Format);
        GroundFile grounds = data.Read(GroundFile.FileName, GroundFile.Format);
        LookFile look = data.Read(LookFile.FileName, LookFile.Format);
        ThrowIfColorsAreMissing(look, pieces, grounds);

        string battleName = data.Read(BattlesFile.FileName, BattlesFile.Format).First;
        BattleFile battle = data.Read(battleName, BattleFile.Format);

        return new GameFiles(
            BattleReader.Read(battleName, battle, pieces, grounds),
            data.Read(PointingFile.FileName, PointingFile.Format),
            data.Read(CameraFile.FileName, CameraFile.Format),
            look,
            data.Read(HudFile.FileName, HudFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format));
    }

    private static void ThrowIfColorsAreMissing(LookFile look, PiecesFile pieces, GroundFile grounds)
    {
        List<string> mistakes =
        [
            .. grounds.Grounds.Keys.Except(look.Grounds.Keys).Select(key => $"'grounds' has no color for '{key}' of {GroundFile.FileName}."),
            .. pieces.Pieces.Keys.Except(look.Pieces.Keys).Select(key => $"'pieces' has no color for '{key}' of {PiecesFile.FileName}."),
        ];

        if (mistakes.Count > 0)
        {
            throw DataMistake.In(LookFile.FileName, mistakes);
        }
    }
}
