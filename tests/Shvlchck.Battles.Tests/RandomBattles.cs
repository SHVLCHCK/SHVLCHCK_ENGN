// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Battles.Tests;

/// <summary>Makes battles that nobody would think of, on small maps, with every kind of action, condition and aim.</summary>
internal static class RandomBattles
{
    private static readonly string[] HeroNames = ["smith", "cook", "archer", "rat", "boar", "giant"];

    /// <summary>Makes the battle of a number. The same number always makes the same one.</summary>
    public static (FightersFile Fighters, BattleFile File) Create(int number)
    {
        RandomNumbers random = new(number);

        while (true)
        {
            BattleFile file = CreateAny(random);

            try
            {
                if (IsUsable(file))
                {
                    return (TestBattle.Fighters, file);
                }
            }
            catch (IndexOutOfRangeException)
            {
                // Somebody large does not fit at the edge.
            }
        }
    }

    private static bool IsUsable(BattleFile file)
    {
        BattleSetup setup = new(TestBattle.Fighters, file, BattleLevel.Normal);
        BattleState state = new(setup);
        return Enumerable.Range(0, setup.Fighters.Length).All(fighter => setup.Fighters[fighter].Round > 1 || state[fighter].IsHere)
            && setup.Fighters.Select(fighter => fighter.Side).Distinct().Count() == 2;
    }

    private static BattleFile CreateAny(RandomNumbers random)
    {
        int columns = random.NextInteger(4, 9);
        int rows = random.NextInteger(3, 8);
        char[][] drawing = [.. Enumerable.Range(0, rows).Select(_ => CreateRow(random, columns))];
        int heroes = random.NextInteger(1, 3);
        int enemies = random.NextInteger(1, 3);

        for (int index = 0; index < heroes + enemies; index++)
        {
            char letter = random.Pick(HeroNames)[0];
            drawing[random.NextInteger(0, rows - 1)][random.NextInteger(0, columns - 1)] = index < heroes ? char.ToUpperInvariant(letter) : letter;
        }

        drawing[random.NextInteger(0, rows - 1)][random.NextInteger(0, columns - 1)] = '1';
        AimKind aim = random.Pick(Enum.GetValues<AimKind>());
        string hero = HeroNames.FirstOrDefault(name => drawing.Any(row => row.Contains(char.ToUpperInvariant(name[0]))), "smith");
        return new BattleFile
        {
            Aim = new BattleAim { Kind = aim, LastRound = random.NextInteger(2, 8), Fighter = aim == AimKind.KeepSafe ? hero : null },
            Legend = TestBattle.Legend,
            Rows = [.. drawing.Select(row => new string(row))],
            Arrivals =
            [
                .. Enumerable.Range(0, random.NextInteger(0, 2)).Select(_ => new BattleArrival
                {
                    Round = random.NextInteger(1, 4),
                    Mark = "north",
                    Fighter = random.Pick(HeroNames[..^1]),
                    Side = random.NextBool(0.2f) ? BattleSide.Heroes : null,
                }),
            ],
        };
    }

    private static char[] CreateRow(RandomNumbers random, int columns)
    {
        return [.. Enumerable.Range(0, columns).Select(_ => random.Pick(".....,,##~".ToCharArray()))];
    }
}
