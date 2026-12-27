// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Opponent;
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
    /// <summary>What <c>battles.json</c> says, with the order of the battles.</summary>
    public required BattlesFile Battles { get; init; }

    /// <summary>The file of the battle in <see cref="Battle"/>.</summary>
    public required string BattleName { get; init; }

    /// <summary>The name of the battle for the player.</summary>
    public required string Title { get; init; }

    /// <summary>The mound that moves away when the villagers have won, or null.</summary>
    public MoundEntry? Mound { get; init; }

    /// <summary>The sentence about the goal and after a victory, or null.</summary>
    public GoalEntry? Goal { get; init; }

    /// <summary>Reads all files.</summary>
    /// <param name="data">The data of the game.</param>
    /// <param name="battleName">The file of the battle, or null for the first one in <c>battles.json</c>.</param>
    /// <param name="level">The level of the computer, which decides who is there, or null for the one in <c>planning.json</c>.</param>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static GameFiles Read(GameData data, string? battleName = null, ComputerLevel? level = null)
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

        BattlesFile battles = data.Read(BattlesFile.FileName, BattlesFile.Format);
        ThrowIfWrong(BattlesFile.FileName, battles.Battles.Count == 0 ? ["'battles' needs at least one battle."] : []);

        // A mistake in a later battle stops the game at the start and the check command, not the player who gets there.
        foreach (string name in battles.Battles)
        {
            BattleFile file = data.Read(name, BattleFile.Format);

            foreach (ComputerLevel each in Enum.GetValues<ComputerLevel>())
            {
                _ = BattleReader.Read(name, file, pieces, badger, grounds, each);
            }
        }

        battleName ??= battles.Battles[0];
        BattleFile battle = data.Read(battleName, BattleFile.Format);

        return new GameFiles(
            BattleReader.Read(battleName, battle, pieces, badger, grounds, level ?? planning.Level),
            data.Read(PointingFile.FileName, PointingFile.Format),
            data.Read(CameraFile.FileName, CameraFile.Format),
            look,
            data.Read(HudFile.FileName, HudFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format),
            planning,
            data.Read(WatchingFile.FileName, WatchingFile.Format))
        {
            Battles = battles,
            BattleName = battleName,
            Title = battle.Title,
            Mound = battle.MoundLeaves,
            Goal = battle.Goal,
        };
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
