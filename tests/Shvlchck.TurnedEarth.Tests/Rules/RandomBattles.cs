// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>
/// Makes battles that nobody would think of, with people of one tile, of two by two, and sometimes of three by three, with every way
/// to strike and every special. In every second battle, areas are hidden.
/// </summary>
internal static class RandomBattles
{
    private const int HeapSteps = 3;

    private static readonly GroundKind[] Grounds =
    [
        new("easy", "easy ground", 1, IsSoft: true),
        new("easy", "easy ground", 1, IsSoft: true),
        new("easy", "easy ground", 1, IsSoft: true),
        new("hard", "hard ground", 1),
        new("slow", "slow ground", 2, IsSoft: true),
        new("slower", "slower ground", 3),
        new("wall", "wall", GridWays.Closed, Hides: true),
        new("water", "water", GridWays.Closed),
    ];

    /// <summary>Makes the battle of a number. The same number always makes the same one.</summary>
    public static BattleSetup Create(int number)
    {
        Random random = new(number);

        while (true)
        {
            BattleSetup setup = CreateAny(random) with { HasHiddenAreas = number % 2 == 1 };

            if (setup.FindMistakes().Count == 0)
            {
                return setup;
            }
        }
    }

    /// <summary>Makes a map with a share of closed tiles.</summary>
    public static BattleMap CreateMap(Random random)
    {
        int columns = random.Next(5, 13);
        int rows = random.Next(4, 10);
        return new BattleMap(columns, [.. Enumerable.Range(0, columns * rows).Select(_ => Grounds[random.Next(Grounds.Length)])]);
    }

    private static BattleSetup CreateAny(Random random)
    {
        BattleMap map = CreateMap(random);
        List<BattlePiece> pieces = [];
        PieceKind[] kinds = [.. Enumerable.Range(0, 5).Select(number => CreateKind(random, number))];

        for (int attempt = 0; attempt < 12; attempt++)
        {
            BattlePiece piece = new($"Somebody {attempt}", kinds[random.Next(kinds.Length)], (Side)random.Next(2), ChooseTile(random, map));
            GridArea area = piece.StartArea;
            bool fits = Enumerable.Range(0, area.TileCount).Select(area.GetTile).All(tile =>
                !map.IsClosed(tile) && !pieces.Any(other => other.StartArea.Contains(tile)));

            if (fits)
            {
                pieces.Add(piece);
            }
        }

        GridPlace[] holes = [.. Enumerable.Range(0, 2).Select(_ => ChooseTile(random, map)).Where(tile => !map.IsClosed(tile)).Distinct()];

        for (int number = 0; holes.Length > 0 && number < 3; number++)
        {
            GridPlace hole = holes[random.Next(holes.Length)];
            pieces.Add(new BattlePiece(
                $"Newcomer {number}", kinds[random.Next(kinds.Length)], (Side)random.Next(2), hole, ComesInRound: random.Next(2, 6)));
        }

        BattleNumbers numbers = new(
            HeartsForPushAgainst: random.Next(3), HeartsForDaze: random.Next(3), TurnsDazed: random.Next(1, 3), TurnsHeld: random.Next(1, 3), HeapSteps);
        return new BattleSetup(map, pieces, numbers) { Holes = holes };
    }

    private static GridPlace ChooseTile(Random random, BattleMap map)
    {
        return new GridPlace(random.Next(map.Columns), random.Next(map.Rows));
    }

    private static PieceKind CreateKind(Random random, int number)
    {
        int size = random.Next(8) switch
        {
            0 => 3,
            < 3 => 2,
            _ => 1,
        };
        int steps = random.Next(7);
        int sight = random.Next(1, 8);
        BlowWay way = (BlowWay)random.Next(3);
        Blow blow = new("strike", random.Next(1, 4), Pushes: random.Next(2) == 0)
        {
            Way = way,
            Reach = way == BlowWay.Beside ? 1 : random.Next(1, Math.Min(sight, 5) + 1),
            MoreHeartsTogether = random.Next(2),
            StepsTaken = random.Next(3),
        };
        Special? special = random.Next(5) switch
        {
            0 or 1 => new Special(SpecialKind.Dig, "dig"),
            2 => new Special(SpecialKind.Feed, "cake") { Hearts = random.Next(1, 4), Uses = random.Next(1, 4) },
            3 => new Special(SpecialKind.Whistle, "whistle") { Rounds = random.Next(1, 4) },
            _ => null,
        };
        return new PieceKind($"kind-{number}", $"Kind {number}", size, random.Next(1, 9), steps < HeapSteps ? 0 : steps, sight, blow, special);
    }
}
