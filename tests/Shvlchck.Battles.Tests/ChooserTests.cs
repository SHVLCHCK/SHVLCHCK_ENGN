// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles.Tests;

/// <summary>A player chooses with keys and with the mouse, and sees before what happens.</summary>
public sealed class ChooserTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly GridPointerSettings Pointing = new() { SecondsBeforeRepeat = 0.3f, SecondsBetweenRepeats = 0.1f };

    [Fact]
    public void PointingAtSomebodyGoesThereAndActs()
    {
        Battle battle = TestBattle.Draw("S..r.\n.....");
        BattleChooser chooser = new(battle, Pointing);

        // The first click after the keys only points.
        Assert.Empty(chooser.Step(PointAt(3, 1) with { IsConfirmed = true }, StepSeconds));
        Assert.Equal("smith", chooser.Fighter?.Name);
        Assert.Equal("hammer", chooser.Action);
        Assert.Equal([BattleCommandKind.Go, BattleCommandKind.Act], chooser.Commands.Select(command => command.Kind));
        Assert.Equal([new GridPlace(0, 1), new GridPlace(1, 1), new GridPlace(2, 1)], chooser.Way);
        Assert.Equal([battle.Find("rat").Number], chooser.Targets);
        Assert.Contains(chooser.Forecast!.Effects, effect => effect.Fighter == battle.Find("rat").Number && effect.IsOut);

        DoAll(battle, chooser.Step(PointAt(3, 1) with { IsConfirmed = true }, StepSeconds));
        Assert.Equal(BattleEnd.EnemiesAreOut, battle.End);
        Assert.Empty(chooser.Step(PointAt(1, 1) with { IsConfirmed = true }, StepSeconds));
        Assert.Null(chooser.Fighter);
    }

    [Fact]
    public void KeysAloneAreEnough()
    {
        Battle battle = TestBattle.Draw("CS..r");
        BattleChooser chooser = new(battle, Pointing);
        chooser.Step(default, StepSeconds);
        Assert.Equal("cook", chooser.Fighter?.Name);
        Press(chooser, new BattleChooserInput { StepsToFighter = 1 });
        Assert.Equal("smith", chooser.Fighter?.Name);
        Assert.Equal(battle.Find("smith").Area.Place, chooser.Tile);

        Press(chooser, new BattleChooserInput { Pointer = new GridPointerInput { StepsRight = 1 } });
        DoAll(battle, Press(chooser, new BattleChooserInput { IsConfirmed = true }));
        Assert.Equal(new GridPlace(2, 0), battle.Find("smith").Area.Place);
        DoAll(battle, Press(chooser, new BattleChooserInput { IsCancelled = true }));
        Assert.Equal(new GridPlace(1, 0), battle.Find("smith").Area.Place);
        Press(chooser, new BattleChooserInput { IsCancelled = true });
        Assert.Null(chooser.Fighter);

        // Nobody is chosen again by itself, because the player wanted it so.
        Press(chooser, default);
        Assert.Null(chooser.Fighter);
        DoAll(battle, Press(chooser, new BattleChooserInput { EndsTurn = true }));
        Assert.Equal(BattleSide.Enemies, battle.Turn);
        Assert.False(chooser.IsTurn);
        Assert.Empty(Press(chooser, new BattleChooserInput { EndsTurn = true }));
    }

    [Fact]
    public void ActionsForFriendsAndForOneselfAreChosenWithTheSameKeys()
    {
        Battle battle = TestBattle.Draw("CS..r");
        battle.State.TakeHealth(battle.Find("smith").Number, 3);
        BattleChooser chooser = new(battle, Pointing);

        // The pan is not for friends, so pointing at the smith means to choose the smith.
        chooser.Step(PointAt(1, 0), StepSeconds);
        Assert.Equal("smith", chooser.FriendToChoose?.Name);
        chooser.Step(PointAt(1, 0) with { StepsToAction = 1 }, StepSeconds);
        Assert.Equal("cake", chooser.Action);
        Assert.Null(chooser.FriendToChoose);
        Assert.Equal(BattleCommandKind.Act, Assert.Single(chooser.Commands).Kind);
        DoAll(battle, chooser.Step(PointAt(1, 0) with { IsConfirmed = true }, StepSeconds));
        Assert.Equal(5, battle.Find("smith").Health);

        // The cook is finished, so the smith is next, and the mouse stays where it is.
        chooser.Step(PointAt(4, 0), StepSeconds);
        Assert.Equal("smith", chooser.Fighter?.Name);
        Assert.Equal(new GridPlace(4, 0), chooser.Tile);
        Assert.False(chooser.ChooseAction("bite"));
        Assert.False(chooser.ChooseFighter(battle.Find("cook").Number));
        Assert.True(chooser.ChooseAction("guard"));
        Assert.Equal(BattleRefusal.TargetIsNotSelf, chooser.Refusal);
        chooser.Step(PointAt(1, 0), StepSeconds);
        Assert.Equal("guard", Assert.Single(chooser.Commands).Action);
        Assert.True(chooser.ChooseAction("hammer"));
        Assert.Equal(BattleCommandKind.Finish, Assert.Single(chooser.Commands).Kind);
    }

    [Fact]
    public void AFriendWhoNeedsNothingCanStillBeChosen()
    {
        BattleChooser chooser = new(TestBattle.Draw("CS..r"), Pointing);
        chooser.Step(PointAt(1, 0) with { StepsToAction = 1 }, StepSeconds);
        Assert.Equal("cake", chooser.Action);
        Assert.Equal("smith", chooser.FriendToChoose?.Name);
        chooser.Step(PointAt(1, 0) with { IsConfirmed = true }, StepSeconds);
        Assert.Equal("smith", chooser.Fighter?.Name);
    }

    [Fact]
    public void ItSaysWhyNothingWouldHappen()
    {
        Battle battle = TestBattle.Draw("S......r\n.#......");
        BattleChooser chooser = new(battle, Pointing);
        chooser.Step(PointAt(7, 1), StepSeconds);
        Assert.Equal(BattleRefusal.TargetIsNotBeside, chooser.Refusal);
        chooser.Step(PointAt(6, 1), StepSeconds);
        Assert.Equal(BattleRefusal.OutOfReach, chooser.Refusal);
        Assert.Empty(chooser.Commands);
        Assert.Null(chooser.Forecast);
        chooser.Step(new BattleChooserInput { Pointer = new GridPointerInput { IsMouseUsed = true } }, StepSeconds);
        Assert.Null(chooser.Tile);
        Assert.Equal(BattleRefusal.None, chooser.Refusal);
    }

    /// <summary>In random battles, whatever the chooser offers is allowed, does what it foretells, and finds everybody who can be got at.</summary>
    [Fact]
    public void WhateverItOffersIsAllowed()
    {
        int offered = 0;

        Parallel.For(0, 400, number =>
        {
            (FightersFile fighters, BattleFile file) = RandomBattles.Create(number);
            Battle battle = new(fighters, file);
            BattleChooser[] choosers = [new(battle, Pointing), new(battle, Pointing, BattleSide.Enemies)];
            RandomNumbers random = new(number);

            for (int step = 0; step < 300 && battle.End == BattleEnd.None; step++)
            {
                BattleChooser chooser = choosers[(int)battle.Turn];
                BattleChooserInput input = PointAt(random.NextInteger(0, battle.Columns - 1), random.NextInteger(0, battle.Rows - 1)) with
                {
                    StepsToAction = random.NextInteger(-1, 1),
                    StepsToFighter = random.NextInteger(0, 9) == 0 ? 1 : 0,
                    IsCancelled = random.NextInteger(0, 9) == 0,
                    EndsTurn = random.NextInteger(0, 29) == 0,
                };
                DoAll(battle, chooser.Step(input, StepSeconds));
                input = new BattleChooserInput { Pointer = input.Pointer };
                chooser.Step(input, StepSeconds);

                if (chooser.Commands.Count > 0 && battle.Turn == chooser.Side && random.NextBool())
                {
                    Interlocked.Increment(ref offered);
                    BattleForecast forecast = chooser.Forecast!;
                    Assert.True(forecast.IsAllowed);
                    IReadOnlyList<BattleCommand> confirmed = chooser.Step(input with { IsConfirmed = true }, StepSeconds);
                    Assert.NotEmpty(confirmed);
                    BattleEvent[] events = [.. confirmed.SelectMany(battle.Do)];
                    Assert.Equal(forecast.Events, events.Take(forecast.Events.Count));
                }
            }
        });
        Assert.True(offered > 2000, $"Only {offered} were confirmed.");
    }

    private static BattleChooserInput PointAt(int column, int row)
    {
        return new BattleChooserInput
        {
            Pointer = new GridPointerInput { IsMouseUsed = true, MousePlace = new Vector2(column + 0.5f, row + 0.5f) },
        };
    }

    /// <summary>Presses something for one step, and lets go of it.</summary>
    private static IReadOnlyList<BattleCommand> Press(BattleChooser chooser, BattleChooserInput input)
    {
        IReadOnlyList<BattleCommand> commands = chooser.Step(input, StepSeconds);
        chooser.Step(default, StepSeconds);
        return commands;
    }

    private static void DoAll(Battle battle, IReadOnlyList<BattleCommand> commands)
    {
        foreach (BattleCommand command in commands)
        {
            battle.Do(command);
        }
    }
}
