// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>Plays thousands of random battles with a badger, and compares everything that it announces with what happens.</summary>
public sealed class RandomBadgerTests
{
    private const int BattleCount = 3000;
    private const int MostCommands = 120;

    [Fact]
    public void WhatHappensIsAlwaysWhatWasAnnounced()
    {
        Counts counts = new();

        Parallel.For(0, BattleCount, number =>
        {
            Battle battle = new(RandomBattles.CreateWithBadger(number));
            Battle before = battle.Copy();
            BattleRules rules = new(battle.Setup);
            List<BattleCommand> commands = [];
            Random random = new(number);

            for (int step = 0; step < MostCommands && battle.Winner is null; step++)
            {
                rules.ListCommands(battle, commands);
                Assert.Equal(battle.HasToCarryOut, commands is [{ Kind: CommandKind.CarryOut }]);
                BattleCommand command = Choose(commands, random);
                before.CopyFrom(battle);

                rules.Do(battle, command);

                RandomBattles.AssertIsPossible(battle);
                AssertBadgerIsPossible(battle);
                AssertAnnouncementStands(before, battle, command);

                if (command.Kind == CommandKind.CarryOut)
                {
                    AssertDidWhatItAnnounced(before, counts);
                }

                counts.Add(before, battle);
            }
        });

        // Without this, battles in which nothing happens would pass too.
        Assert.True(counts.Charges > 1000 && counts.Bursts > 1000, $"{counts.Charges} charges, {counts.Bursts} bursts.");
        Assert.True(counts.Hits > 500 && counts.Stuck > 500, $"{counts.Hits} hits, {counts.Stuck} times stuck.");
        Assert.True(counts.Stopped > 20 && counts.Clouds > 100, $"{counts.Stopped} times stopped, {counts.Clouds} clouds.");
        Assert.True(counts.DrivenOff > 20 && counts.Called > 20, $"{counts.DrivenOff} times driven off, {counts.Called} called.");
    }

    [Fact]
    public void ExactlyTheCommandsInTheListAreAllowed()
    {
        Parallel.For(0, 400, number =>
        {
            Battle battle = RandomBattles.Play(RandomBattles.CreateWithBadger(number), number, mostCommands: number % 40);
            BattleRules rules = new(battle.Setup);
            List<BattleCommand> listed = [];
            rules.ListCommands(battle, listed);
            int badger = battle.Setup.Badger;
            IEnumerable<GridPlace> tiles = Enumerable.Range(0, battle.Setup.Map.Columns * battle.Setup.Map.Rows)
                .Select(index => new GridPlace(index % battle.Setup.Map.Columns, index / battle.Setup.Map.Columns));
            BattleCommand[] all =
            [
                BattleCommand.EndTurn,
                BattleCommand.CarryOut(badger),
                BattleCommand.Finish(badger),
                .. tiles.SelectMany(tile => (BattleCommand[])
                    [BattleCommand.AnnounceCharge(badger, tile), BattleCommand.DigIn(badger, tile), BattleCommand.Go(badger, tile)]),
            ];

            Assert.Equal(listed.Count, listed.Distinct().Count());
            Assert.Equal(
                all.Where(command => rules.Check(battle, command) == Refusal.None).ToHashSet(),
                listed.Where(command => command.Piece == badger || command.Kind == CommandKind.EndTurn).ToHashSet());
        });
    }

    /// <summary>Otherwise the badger could find out what is hidden from it, only by trying what it can announce.</summary>
    [Fact]
    public void WhatASideCannotSeeNeverChangesWhatCanBeAnnounced()
    {
        int changes = 0;

        Parallel.For(0, 1500, half =>
        {
            int number = (half * 2) + 1;
            Battle battle = RandomBattles.Play(RandomBattles.CreateWithBadger(number), number, mostCommands: half % 50);

            foreach (Side side in Enum.GetValues<Side>())
            {
                Battle changed = battle.Copy();
                Interlocked.Add(ref changes, RandomBattles.ChangeWhatIsHidden(changed, side, new Random(number)));
                Assert.True(new SideView(battle, side).IsSameAs(new SideView(changed, side)), $"In battle {number}, the {side} noticed something.");

                if (battle.Turn == side && battle.Winner is null && changed.Winner is null)
                {
                    Assert.Equal(List(battle), List(changed));
                }
            }
        });

        Assert.True(changes > 3000, $"Only {changes} things were changed.");
    }

    [Fact]
    public void ACopyAndABattleThatIsPlayedAgainEndTheSameWay()
    {
        Parallel.For(0, 500, number =>
        {
            BattleSetup setup = RandomBattles.CreateWithBadger(number);
            Battle first = RandomBattles.Play(setup, number, MostCommands);
            Battle second = RandomBattles.Play(setup, number, MostCommands);
            Assert.True(first.IsSameAs(second), $"Battle {number} ended in two ways.");
            Assert.True(first.ContinueWith(setup).IsSameAs(first), $"Battle {number} did not go on as it was.");
        });
    }

    private static List<BattleCommand> List(Battle battle)
    {
        List<BattleCommand> commands = [];
        new BattleRules(battle.Setup).ListCommands(battle, commands);
        return commands;
    }

    /// <summary>What is rare is chosen more often, or the badger would hardly ever meet a ditch.</summary>
    private static BattleCommand Choose(List<BattleCommand> commands, Random random)
    {
        BattleCommand[] rare = [.. commands.Where(command =>
            command.Kind is CommandKind.AnnounceCharge or CommandKind.DigIn or CommandKind.Dig or CommandKind.Strike)];
        BattleCommand[] charges = [.. rare.Where(command => command.Kind == CommandKind.AnnounceCharge)];
        return charges.Length > 0 && random.Next(2) == 0 ? charges[random.Next(charges.Length)]
            : rare.Length > 0 && random.Next(3) > 0 ? rare[random.Next(rare.Length)]
            : commands[random.Next(commands.Count)];
    }

    private static void AssertBadgerIsPossible(Battle battle)
    {
        PieceState badger = battle.GetPiece(battle.Setup.Badger);
        Assert.True(!badger.IsUnderground || (battle.Announced.Deed == AnnouncedDeed.Burst && !badger.IsStuck));
        Assert.True(!badger.IsStuck || (badger.IsHere && battle.Announced.Deed == AnnouncedDeed.None) || badger.IsOut);

        // The way that it announces is open, and somebody could dig in it.
        GridPlace[] tiles = [.. Enumerable.Range(0, battle.Announced.TileCount).Select(battle.Announced.GetTile)];
        Assert.All(tiles, tile => Assert.False(battle.Setup.Map.IsClosed(tile)));
        Assert.True(tiles.Length == 0 || tiles.Any(tile => battle.Setup.Map.GetGround(tile).IsSoft));
    }

    /// <summary>Nothing but the badger itself ever changes what is announced or where it stands, and nobody hurts it while it is not stuck.</summary>
    private static void AssertAnnouncementStands(Battle before, Battle after, BattleCommand command)
    {
        int badger = before.Setup.Badger;

        if (command.Piece != badger)
        {
            Assert.Equal(before.Announced, after.Announced);
            Assert.Equal(before.GetPiece(badger).Place, after.GetPiece(badger).Place);
        }

        Assert.True(before.GetPiece(badger).IsStuck || before.GetPiece(badger).Hearts <= after.GetPiece(badger).Hearts);

        if (before.Announced.Deed == AnnouncedDeed.None && after.Announced.Deed != AnnouncedDeed.None)
        {
            Assert.Equal(before.Round + 1, after.Announced.Round);
            Assert.False(after.Announced.IsSameDeedAs(before.LastDeed));
        }
    }

    private static void AssertDidWhatItAnnounced(Battle before, Counts counts)
    {
        Announcement announced = before.Announced;
        Battle after = before.Copy();
        List<BadgerHit> hits = [];
        BadgerDeed deed = Badgers.CarryOut(after, hits);
        int badger = before.Setup.Badger;
        Assert.Equal((announced, announced), (deed.Announced, after.LastDeed));
        Assert.Equal(after.GetArea(badger), deed.EndsAt);
        Assert.Equal(announced.Round, before.Round);

        // It ends somewhere on its way, and only a ditch or somebody ends the way earlier.
        GridArea[] way = [.. Enumerable.Range(0, announced.Steps + 1).Select(step => announced.From.Move(announced.Direction, step))];
        Assert.Contains(deed.EndsAt, way);
        Assert.True(deed.EndsAt == announced.EndsAt || deed.IsStuck || deed.IsStoppedBySomebody);
        Assert.Equal(deed.IsStuck, after.GetPiece(badger).IsStuck);
        GridArea[] gone = [.. way.TakeWhile(area => area != deed.EndsAt), deed.EndsAt];
        bool comesToDitch = gone.Skip(announced.Deed == AnnouncedDeed.Charge ? 1 : 0).Any(area => HasDitch(before, area));
        Assert.Equal(comesToDitch, deed.IsStuck);

        for (int piece = 0; piece < before.PieceCount; piece++)
        {
            BadgerHit[] own = [.. hits.Where(hit => hit.Piece == piece)];
            Assert.InRange(own.Length, 0, 1);

            if (own.Length == 0)
            {
                // Nothing happens to anybody whom it does not hit.
                Assert.True(piece == badger || before.GetPiece(piece) == after.GetPiece(piece) || after.GetPiece(piece).IsWaiting);
                continue;
            }

            Assert.True(announced.Touches(before.GetArea(piece)), "It hit somebody who stood on no marked tile.");
            Assert.Equal(before.GetPiece(piece).Hearts - own[0].Hearts, after.GetPiece(piece).Hearts);
            Assert.True(own[0].IsOut || own[0].PushedTo is not null || deed.IsStoppedBySomebody);
        }

        counts.Add(deed, hits.Count);
    }

    private static bool HasDitch(Battle battle, GridArea area)
    {
        return Enumerable.Range(0, area.TileCount).Any(index => battle.GetEarth(area.GetTile(index)) == Earth.Ditch);
    }

    /// <summary>How often the rare things happened.</summary>
    private sealed class Counts
    {
        private int charges;
        private int bursts;
        private int hits;
        private int stuck;
        private int stopped;
        private int clouds;
        private int drivenOff;
        private int called;

        public int Charges => charges;

        public int Bursts => bursts;

        public int Hits => hits;

        public int Stuck => stuck;

        public int Stopped => stopped;

        public int Clouds => clouds;

        public int DrivenOff => drivenOff;

        public int Called => called;

        public void Add(BadgerDeed deed, int hitCount)
        {
            Interlocked.Increment(ref deed.Announced.Deed == AnnouncedDeed.Charge ? ref charges : ref bursts);
            Interlocked.Add(ref hits, hitCount);
            Interlocked.Add(ref stuck, deed.IsStuck ? 1 : 0);
            Interlocked.Add(ref stopped, deed.IsStoppedBySomebody ? 1 : 0);
        }

        public void Add(Battle before, Battle after)
        {
            int badger = after.Setup.Badger;
            Interlocked.Add(ref clouds, before.Cloud != after.Cloud ? 1 : 0);
            Interlocked.Add(ref drivenOff, after.GetPiece(badger).IsOut ? 1 : 0);
            Interlocked.Add(ref called, Enumerable.Range(0, after.PieceCount).Count(piece =>
                before.GetPiece(piece).ComesInRound == PieceState.NotCalled && after.GetPiece(piece).ComesInRound != PieceState.NotCalled));
        }
    }
}
