// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Planning;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

/// <summary>The computer on both sides of the battle against the badger.</summary>
public sealed class BadgerFightTests
{
    private const int Situations = 2000;
    private const int MostRounds = 18;

    /// <summary>As long as the heroine stands, nobody is ever in a situation in which the badger cannot be beaten any more.</summary>
    [Fact]
    public void WheneverTheHeroineStillStandsACarefulPlayerGetsItStuck()
    {
        int[] rounds = new int[Situations];

        Parallel.For(0, Situations, new ParallelOptions { MaxDegreeOfParallelism = 8 }, number =>
        {
            Battle battle = CreateSituation(new Random(number));
            rounds[number] = CountRoundsUntilStuck(battle, number);
        });

        int[] never = [.. Enumerable.Range(0, Situations).Where(number => rounds[number] > MostRounds)];
        Assert.True(never.Length == 0, $"{never.Length} times it never got stuck, such as in {string.Join(' ', never.Take(10))}. Mean {rounds.Average()}, max {rounds.Max()}");
    }

    /// <summary>Puts the heroine, the badger and some others anywhere in the den, with some ditches and heaps.</summary>
    private static Battle CreateSituation(Random random)
    {
        BattleSetup den = TestFiles.Den.Battle;
        BattleMap map = den.Map;
        List<BattlePiece> pieces = [];

        foreach (BattlePiece piece in den.Pieces.Where(piece => !piece.ComesLater))
        {
            bool mustBeThere = piece.Kind.Badger is not null || piece.Kind.Key == "heroine";

            if (!mustBeThere && random.Next(2) == 0)
            {
                continue;
            }

            BattlePiece moved;

            do
            {
                moved = piece with { Start = new GridPlace(random.Next(map.Columns), random.Next(map.Rows)) };
            }
            while (!IsFree(den, pieces, moved.StartArea));

            pieces.Add(moved);
        }

        Battle battle = new(den with { Pieces = pieces });
        int badger = battle.Setup.Badger;
        battle.Change(badger, battle.GetPiece(badger) with { Hearts = random.Next(1, battle.GetKind(badger).Hearts + 1) });

        for (int dug = random.Next(6); dug > 0; dug--)
        {
            GridPlace tile = new(random.Next(map.Columns), random.Next(map.Rows));

            if (!map.IsClosed(tile) && map.GetGround(tile).IsSoft && !battle.IsHole(tile) && battle.FindPieceAt(tile) == Battle.Nobody)
            {
                battle.SetEarth(tile, random.Next(2) == 0 ? Earth.Ditch : Earth.Heap);
            }
        }

        battle.LookAround();
        return battle;
    }

    private static bool IsFree(BattleSetup den, List<BattlePiece> pieces, GridArea area)
    {
        return Enumerable.Range(0, area.TileCount).Select(area.GetTile).All(tile =>
            !den.Map.IsClosed(tile) && !den.Holes.Contains(tile) && !pieces.Any(other => other.StartArea.Contains(tile)));
    }

    /// <summary>Lets the careful player play against raiders who do nothing. Only the badger does what it always does.</summary>
    private static int CountRoundsUntilStuck(Battle battle, int seed)
    {
        PlanningFile planning = TestFiles.Den.Planning;
        PlannerSettings settings = planning.GetPlannerSettings(ComputerLevel.Normal);
        RandomNumbers random = new(seed);
        BattleRules rules = new(battle.Setup);
        SideView villagers = new(battle, Side.Villagers);
        SideNotes notes = new(villagers);
        int badger = battle.Setup.Badger;

        while (battle.Round <= MostRounds && !battle.GetPiece(badger).IsStuck && battle.Winner is null)
        {
            if (battle.Turn == Side.Villagers)
            {
                ComputerTurn turn = new(battle, notes, planning.ToJudgeSettings(), settings, random);

                while (!turn.IsDone)
                {
                    turn.Step(1000);
                }

                foreach (BattleCommand command in turn.Commands)
                {
                    rules.Do(battle, command);
                }
            }
            else
            {
                if (battle.HasToCarryOut)
                {
                    rules.Do(battle, BattleCommand.CarryOut(badger));

                    if (battle.GetPiece(badger).IsStuck)
                    {
                        break;
                    }
                }

                if (BattleRules.CheckPiece(battle, badger) == Refusal.None)
                {
                    rules.Do(battle, BadgerMind.Choose(new SideView(battle, Side.Raiders), random));
                }

                if (battle.Turn == Side.Raiders)
                {
                    rules.Do(battle, BattleCommand.EndTurn);
                }
            }

            villagers.Update(battle);
            notes.Update(villagers);
        }

        return battle.GetPiece(badger).IsStuck ? battle.Round : MostRounds + 1;
    }
}
