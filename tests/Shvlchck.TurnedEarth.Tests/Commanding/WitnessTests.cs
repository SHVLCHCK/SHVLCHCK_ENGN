// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.TurnedEarth.Tests.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Commanding;

/// <summary>What the villagers see of the commands of the raiders, and that nothing tells about the rest.</summary>
public sealed class WitnessTests
{
    private const int Villager = 0;
    private const int Raider = 1;

    private static readonly Confirming NoConfirming = new() { Going = false, Uncovering = false, Striking = false, Helping = false, EndOfTurn = false };

    private static HudTexts Texts => TestFiles.Game.Hud.Texts;

    [Fact]
    public void WhoeverComesOutOfTheDarkIsSeenFromTheFirstSeenTileOn()
    {
        DoneCommand done = LetRaider("A.......b", sight: 4, BattleCommand.Go(Raider, new GridPlace(3, 0)));

        Assert.Equal([true, true, true, true, false, false], done.HiddenOnWay);
        Assert.True(done.IsSeen);
        Assert.Equal("b comes into sight.", WatchingText.Describe(done, Texts));
    }

    [Fact]
    public void AWayInTheDarkIsNeverMentioned()
    {
        DoneCommand done = LetRaider("A.......b", sight: 2, BattleCommand.Go(Raider, new GridPlace(4, 0)));

        Assert.False(done.IsSeen);
        Assert.Null(done.Actor);
    }

    [Fact]
    public void WhoeverPassesAGapIsSeenOnlyThere()
    {
        // The villager sees through one gap between two walls.
        string drawing =
            """
            .....
            ##.##
            ..A..
            """.Replace(".....", "b....", StringComparison.Ordinal);
        DoneCommand done = LetRaider(drawing, sight: 5, BattleCommand.Go(Raider, new GridPlace(4, 2)));

        Assert.Contains(true, done.HiddenOnWay);
        Assert.Contains(false, done.HiddenOnWay);
        Assert.Equal("b passes by.", WatchingText.Describe(done, Texts));
    }

    [Fact]
    public void ABlowFromTheDarkNamesOnlyWhoeverIsStruck()
    {
        Battle battle = CreateHidden("A...b", Somebody("A", sight: 2), Thrower("b", reach: 4, sight: 5));
        BattleRules rules = new(battle.Setup);
        rules.Do(battle, BattleCommand.EndTurn);
        BattleCommand strike = BattleCommand.Strike(Raider, Villager);

        // A rule says that nobody may strike who was unseen at the beginning of the turn, but the texts must not rely on it.
        DoneCommand done = Witness.Describe(battle, rules, strike, Side.Villagers);

        Assert.True(done.IsSeen);
        Assert.Null(done.Actor);
        Assert.Equal("Something from the dark hits A, who loses 1 of 5 hearts.", WatchingText.Describe(done, Texts));
    }

    [Fact]
    public void TheOwnSideSeesAllOfItsWay()
    {
        Battle battle = CreateHidden("A.......b", Somebody("A", sight: 1), Somebody("b", sight: 1));

        DoneCommand done = Witness.Describe(battle, new BattleRules(battle.Setup), BattleCommand.Go(Villager, new GridPlace(1, 0)), Side.Villagers);

        Assert.True(done.IsSeen);
        Assert.Empty(done.HiddenOnWay);
    }

    [Fact]
    public void TheListLeavesOutTheWayToABlow()
    {
        Battle battle = Create("A....b", Somebody("A"), Somebody("b", steps: 5));
        Commander commander = StartRaiders(battle);
        commander.DoForComputer(BattleCommand.Go(Raider, new GridPlace(1, 0)));
        commander.DoForComputer(BattleCommand.Strike(Raider, Villager));

        string line = Assert.Single(WatchingText.ListHappened(commander.Happened, Texts));

        Assert.StartsWith("b strikes A", line);
        Assert.Equal([Texts.Watching.NothingSeen], WatchingText.ListHappened([], Texts));
    }

    /// <summary>
    /// When the player is told nothing, nothing that they know may have changed. When they are told something, it never names somebody
    /// whom they did not see.
    /// </summary>
    [Fact]
    public void WhatIsNotToldChangesNothingAndNobodyUnseenIsNamed()
    {
        int unseen = 0;
        int nameless = 0;

        Parallel.For(0, 1500, half =>
        {
            Battle battle = new(RandomBattles.Create((half * 2) + 1));
            BattleRules rules = new(battle.Setup);
            List<BattleCommand> commands = [];
            Random random = new(half);

            for (int step = 0; step < 60 && battle.Winner is null; step++)
            {
                rules.ListCommands(battle, commands);
                BattleCommand command = commands[random.Next(commands.Count)];
                Side watching = battle.Turn.GetOther();
                SideView before = new(battle, watching);
                (Side turn, int round) = (battle.Turn, battle.Round);
                DoneCommand done = Witness.Describe(battle, rules, command, watching);
                rules.Do(battle, command);

                // The end of a turn changes a lot by itself, and everybody sees it.
                if ((battle.Turn, battle.Round) != (turn, round) || battle.Winner is not null || command.Kind is CommandKind.Finish or CommandKind.EndTurn)
                {
                    continue;
                }

                if (!done.IsSeen)
                {
                    Interlocked.Increment(ref unseen);
                    Assert.True(before.IsSameAs(new SideView(battle, watching)), $"Nobody told the {watching} about {command}.");
                }
                else if (done.Actor is null)
                {
                    Interlocked.Increment(ref nameless);
                    Assert.DoesNotMatch($"{battle.Setup.Pieces[command.Piece].Name}\\b", WatchingText.Describe(done, Texts));
                }
            }
        });

        Assert.True(unseen > 1000 && nameless > 20, $"{unseen} were unseen, and {nameless} without a name.");
    }

    [Fact]
    public void APersonLeadsOnlyTheirSideAndAlwaysSeesWhatItKnows()
    {
        Battle battle = CreateHidden("A.......b", Somebody("A", sight: 2), Somebody("b", sight: 2));
        Commander commander = StartRaiders(battle);
        Assert.False(commander.IsLed);

        commander.Step(new CommanderInput { Tile = new GridPlace(8, 0), IsChoosePressed = true, IsEndTurnPressed = true, IsFinishPressed = true });
        commander.Step(new CommanderInput { Tile = new GridPlace(8, 0), IsChoosePressed = true, IsEndTurnPressed = true, IsFinishPressed = true });

        Assert.Equal((Side.Raiders, Battle.Nobody), (battle.Turn, commander.Chosen));
        Assert.Equal(Side.Villagers, commander.View.Side);
        Assert.Null(commander.View.FindPiece(Raider));
    }

    [Fact]
    public void TheComputerCannotLeadTheSideOfAPerson()
    {
        Commander commander = new(Create("A..b", Somebody("A"), Somebody("b")), NoConfirming, viewer: Side.Villagers);

        Assert.Throws<InvalidOperationException>(() => commander.DoForComputer(BattleCommand.EndTurn));
    }

    private static DoneCommand LetRaider(string drawing, int sight, BattleCommand command)
    {
        Commander commander = StartRaiders(CreateHidden(drawing, Somebody("A", sight: sight), Somebody("b", steps: 9)));
        return commander.DoForComputer(command);
    }

    private static Commander StartRaiders(Battle battle)
    {
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);
        return new Commander(battle, NoConfirming, viewer: Side.Villagers);
    }
}
