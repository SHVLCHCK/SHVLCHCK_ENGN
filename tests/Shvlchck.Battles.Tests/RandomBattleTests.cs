// 261230_code
// 261230_documentation
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles.Tests;

/// <summary>Plays thousands of battles by chance, and looks after every command whether the rules still hold.</summary>
public sealed class RandomBattleTests
{
    private const int BattleCount = 3000;

    [Fact]
    public void ForeseeingAndDoingAgreeAndNothingImpossibleHappens()
    {
        int acts = 0;
        HashSet<BattleEventKind> kinds = [];
        HashSet<BattleEnd> ends = [];

        Parallel.For(0, BattleCount, number =>
        {
            (FightersFile fighters, BattleFile file) = RandomBattles.Create(number);
            Battle battle = new(fighters, file);
            RandomNumbers random = new(number);

            while (battle.End == BattleEnd.None)
            {
                BattleCommand command = Choose(battle, random);
                BattleForecast forecast = battle.Foresee(command);
                string before = battle.Describe();
                Assert.True(forecast.IsAllowed);
                IReadOnlyList<BattleEvent> events = battle.Do(command);

                // The turn can pass by itself afterwards, which is not a part of the command.
                Assert.Equal(forecast.Events, events.Take(forecast.Events.Count));
                Assert.NotEqual(before, battle.Describe());
                AssertEffectsAre(battle, forecast, command);
                AssertIsPossible(battle);

                lock (kinds)
                {
                    acts += command.Kind == BattleCommandKind.Act ? 1 : 0;
                    kinds.UnionWith(events.Select(happened => happened.Kind));
                }
            }

            Assert.Empty(battle.ListCommands());

            lock (kinds)
            {
                ends.Add(battle.End);
            }
        });

        // Otherwise the battles would not try everything.
        Assert.True(acts > 5000, $"There were only {acts} actions.");
        Assert.Equal(Enum.GetValues<BattleEventKind>().Order(), kinds.Order());
        Assert.Equal(Enum.GetValues<BattleEnd>().Length - 1, ends.Count);
    }

    [Fact]
    public void EveryCommandIsEitherListedOrRefusedWithAReason()
    {
        Parallel.For(0, 300, number =>
        {
            Battle battle = Play(number, mostCommands: number % 12);
            HashSet<BattleCommand> listed = [.. battle.ListCommands()];
            string before = battle.Describe();

            foreach (BattleCommand command in ListEverything(battle))
            {
                BattleRefusal refusal = battle.Check(command);
                Assert.Equal(listed.Contains(command), refusal == BattleRefusal.None);
                Assert.Equal(refusal, battle.Foresee(command).Refusal);
            }

            Assert.Equal(before, battle.Describe());
        });
    }

    [Fact]
    public void TheSameChoicesGiveTheSameBattle()
    {
        for (int number = 0; number < 200; number++)
        {
            Assert.Equal(Play(number, 1000).Describe(), Play(number, 1000).Describe());
        }
    }

    [Fact]
    public void ABattleThatWasWrittenDownGoesOnInTheSameWay()
    {
        for (int number = 0; number < 300; number++)
        {
            (FightersFile fighters, BattleFile file) = RandomBattles.Create(number);
            Battle battle = Play(number, mostCommands: 1 + (number % 9));
            string text = JsonSerializer.Serialize(battle.Save());
            Battle continued = Battle.Continue(fighters, file, JsonSerializer.Deserialize<SavedBattle>(text)!);
            Assert.Equal(battle.State.FindKey(), continued.State.FindKey());

            RandomNumbers random = new(number);
            RandomNumbers sameRandom = new(number);

            while (battle.End == BattleEnd.None)
            {
                Assert.Equal(battle.Do(Choose(battle, random)), continued.Do(Choose(continued, sameRandom)));
            }

            Assert.Equal(battle.Describe(), continued.Describe());
        }
    }

    [Fact]
    public void GoingAndThenActingIsForeseenTogether()
    {
        int found = 0;

        for (int number = 0; number < 400; number++)
        {
            Battle battle = Play(number, mostCommands: number % 5);
            BattleCommand[] ways = [.. battle.ListCommands().Where(command => command.Kind == BattleCommandKind.Go)];

            if (ways.Length == 0)
            {
                continue;
            }

            BattleCommand go = ways[^1];
            Battle other = Play(number, mostCommands: number % 5);
            other.Do(go);

            foreach (BattleCommand act in other.ListCommands().Where(command => command.Kind == BattleCommandKind.Act && command.Fighter == go.Fighter))
            {
                Assert.Equal(other.Foresee(act).Events, battle.Foresee(go, act).Events.Skip(1));
                found++;
            }
        }

        Assert.True(found > 20, $"Only {found} were compared.");
    }

    private static Battle Play(int number, int mostCommands)
    {
        (FightersFile fighters, BattleFile file) = RandomBattles.Create(number);
        Battle battle = new(fighters, file);
        RandomNumbers random = new(number + 1000);

        for (int count = 0; count < mostCommands && battle.End == BattleEnd.None; count++)
        {
            battle.Do(Choose(battle, random));
        }

        return battle;
    }

    /// <summary>Chooses by chance, and rather an action than anything else, because battles would only consist of going otherwise.</summary>
    private static BattleCommand Choose(Battle battle, RandomNumbers random)
    {
        IReadOnlyList<BattleCommand> commands = battle.ListCommands();
        BattleCommand[] acts = [.. commands.Where(command => command.Kind == BattleCommandKind.Act)];
        return acts.Length > 0 && random.NextBool(0.7f) ? random.Pick(acts) : random.Pick(commands);
    }

    private static IEnumerable<BattleCommand> ListEverything(Battle battle)
    {
        string[] actions = [.. TestBattle.Fighters.Actions.Keys, "sing"];

        for (int fighter = -1; fighter <= battle.Fighters.Count; fighter++)
        {
            yield return BattleCommand.Finish(fighter);
            yield return BattleCommand.TakeBack(fighter);

            for (int tile = 0; tile < battle.Columns * battle.Rows; tile++)
            {
                yield return BattleCommand.Go(fighter, new GridPlace(tile % battle.Columns, tile / battle.Columns));
            }

            foreach (string action in actions)
            {
                for (int target = -1; target <= battle.Fighters.Count; target++)
                {
                    yield return BattleCommand.Act(fighter, action, target);
                }
            }
        }
    }

    private static void AssertEffectsAre(Battle battle, BattleForecast forecast, BattleCommand command)
    {
        if (command.Kind == BattleCommandKind.EndTurn)
        {
            return;
        }

        foreach (BattleEffect effect in forecast.Effects)
        {
            BattleFighter fighter = battle.Fighters[effect.Fighter];
            Assert.Equal(effect.HealthAfter, fighter.Health);
            Assert.True(effect.IsOut || effect.To == fighter.Area.Place);
        }
    }

    private static void AssertIsPossible(Battle battle)
    {
        HashSet<GridPlace> taken = [];

        foreach (BattleFighter fighter in battle.Fighters)
        {
            Assert.InRange(fighter.Health, 0, fighter.Kind.Health);

            for (int index = 0; fighter.IsHere && index < fighter.Area.TileCount; index++)
            {
                GridPlace tile = fighter.Area.GetTile(index);
                Assert.NotEqual(true, battle.GetTile(tile).IsClosed);
                Assert.True(taken.Add(tile), $"Two stand on {tile}.");
                Assert.Same(fighter, battle.FindFighterAt(tile));
            }
        }

        for (int tile = 0; tile < battle.Columns * battle.Rows; tile++)
        {
            GridPlace place = new(tile % battle.Columns, tile / battle.Columns);
            Assert.Equal(taken.Contains(place), battle.FindFighterAt(place) is not null);
        }
    }
}
