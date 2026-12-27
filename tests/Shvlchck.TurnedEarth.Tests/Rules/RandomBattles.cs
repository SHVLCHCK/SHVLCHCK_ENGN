// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>Makes battles that nobody would think of, with people of one tile, of two by two, and sometimes of three by three.</summary>
internal static class RandomBattles
{
    private static readonly GroundKind[] Grounds =
    [
        new("easy", "easy ground", 1),
        new("easy", "easy ground", 1),
        new("easy", "easy ground", 1),
        new("slow", "slow ground", 2),
        new("slower", "slower ground", 3),
        new("wall", "wall", GridWays.Closed),
    ];

    /// <summary>Makes the battle of a number. The same number always makes the same one.</summary>
    public static BattleSetup Create(int number)
    {
        Random random = new(number);

        while (true)
        {
            BattleSetup setup = CreateAny(random);

            if (setup.FindMistakes().Count == 0)
            {
                return setup;
            }
        }
    }

    private static BattleSetup CreateAny(Random random)
    {
        int columns = random.Next(5, 13);
        int rows = random.Next(4, 10);
        BattleMap map = new(columns, [.. Enumerable.Range(0, columns * rows).Select(_ => Grounds[random.Next(Grounds.Length)])]);
        List<BattlePiece> pieces = [];

        for (int attempt = 0; attempt < 12; attempt++)
        {
            BattlePiece piece = CreatePiece(random, map, attempt);
            GridArea area = piece.StartArea;
            bool fits = Enumerable.Range(0, area.TileCount).Select(area.GetTile).All(tile =>
                !map.IsClosed(tile) && !pieces.Any(other => other.StartArea.Contains(tile)));

            if (fits)
            {
                pieces.Add(piece);
            }
        }

        return new BattleSetup(map, pieces, HeartsForPushAgainst: random.Next(3));
    }

    private static BattlePiece CreatePiece(Random random, BattleMap map, int number)
    {
        int size = random.Next(8) switch
        {
            0 => 3,
            < 4 => 2,
            _ => 1,
        };
        Blow blow = new("strike", random.Next(1, 4), Pushes: random.Next(2) == 0);
        PieceKind kind = new($"kind-{number}", $"Kind {number}", size, random.Next(1, 9), random.Next(7), blow);
        GridPlace start = new(random.Next(map.Columns), random.Next(map.Rows));
        return new BattlePiece($"Somebody {number}", kind, (Side)random.Next(2), start);
    }
}
