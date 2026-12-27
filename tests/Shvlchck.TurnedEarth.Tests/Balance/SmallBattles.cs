// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Balance.Files;
using Shvlchck.Games.TurnedEarth.Balance.Playing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Balance;

/// <summary>Battles that are played in a moment, and the files of the real program.</summary>
internal static class SmallBattles
{
    /// <summary>What the real program reads, with the maps on which the real numbers are measured.</summary>
    public static BalanceFiles Real { get; } = ReadReal();

    /// <summary>A mirrored battle of a smith and a beekeeper on each side, with the numbers of the real game.</summary>
    public static MeasuredBattle Mirror { get; } = new(
        "small",
        DrawnBattle.CreateSetup(
            """
            ........
            ......r.
            ..#...q.
            .Q...#..
            .R......
            ........
            """,
            [Rename("smith", "Q"), Rename("beekeeper", "R"), Rename("smith", "q"), Rename("beekeeper", "r")]) with
        {
            Pieces =
            [
                Place("smith", Side.Villagers, 1, 2), Place("beekeeper", Side.Villagers, 1, 1),
                Place("smith", Side.Raiders, 6, 3), Place("beekeeper", Side.Raiders, 6, 4),
            ],
        },
        LastRound: 40,
        IsMirrored: true);

    private static BalanceFiles ReadReal()
    {
        using GameData ownData = GameData.Open(typeof(FairnessFile).Assembly);
        using GameData gameData = GameData.OpenFolder(TestFiles.GameFolder);
        return BalanceFiles.Read(ownData, gameData);
    }

    private static PieceKind Rename(string key, string letter)
    {
        return FindKind(key) with { Key = letter };
    }

    private static BattlePiece Place(string key, Side side, int column, int row)
    {
        return new BattlePiece(key, FindKind(key), side, new(column, row));
    }

    private static PieceKind FindKind(string key)
    {
        return TestFiles.Night.Battle.Pieces.First(piece => piece.Kind.Key == key).Kind;
    }
}
