// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.TurnedEarth.Tests.Grid;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>Plays thousands of random battles without a window, and checks in every step what must always be true.</summary>
public sealed class RandomBattleTests
{
    private const int BattleCount = 4000;
    private const int MostCommands = 80;

    [Fact]
    public void WhatMustAlwaysBeTrueIsTrueInEveryStep()
    {
        int[] doneByKind = new int[Enum.GetValues<CommandKind>().Length];
        int largePieces = 0;
        int wonBattles = 0;

        Parallel.For(0, BattleCount, number =>
        {
            Battle end = Play(number, command => Interlocked.Increment(ref doneByKind[(int)command.Kind]));
            Interlocked.Add(ref largePieces, end.Setup.Pieces.Count(piece => piece.Kind.Size == 2));
            Interlocked.Add(ref wonBattles, end.Winner is null ? 0 : 1);
        });

        // Without this, battles in which nothing happens would pass too.
        Assert.All(doneByKind, count => Assert.True(count > 1000, $"Of some kind of command there were only {count}."));
        Assert.True(largePieces > 1000 && wonBattles > 500, $"{largePieces} large ones, {wonBattles} won battles.");
    }

    [Fact]
    public void TheSameCommandsEndTheSameWay()
    {
        Parallel.For(0, BattleCount / 4, number =>
        {
            List<BattleCommand> commands = [];
            Battle first = Play(number, commands.Add);
            Battle second = new(first.Setup);
            BattleRules otherRules = new(first.Setup);

            foreach (BattleCommand command in commands)
            {
                otherRules.Do(second, command);
            }

            Assert.True(first.IsSameAs(second), $"Battle {number} ended in two ways.");
        });
    }

    /// <summary>The list of commands and the check of a single one are two parts of the rules, and must never differ.</summary>
    [Fact]
    public void ExactlyTheCommandsInTheListAreAllowed()
    {
        Parallel.For(0, 300, number =>
        {
            Battle battle = Play(number, _ => { }, mostCommands: number % 30);
            BattleRules rules = new(battle.Setup);
            List<BattleCommand> listed = [];
            rules.ListCommands(battle, listed);

            BattleCommand[] allowed = [.. ListEveryCommand(battle).Where(command => rules.Check(battle, command) == Refusal.None)];

            Assert.Equal(listed.Count, listed.Distinct().Count());
            Assert.Equal(allowed.ToHashSet(), listed.ToHashSet());
        });
    }

    private static IEnumerable<BattleCommand> ListEveryCommand(Battle battle)
    {
        yield return BattleCommand.EndTurn;

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            yield return BattleCommand.Finish(piece);
            yield return BattleCommand.TakeBack(piece);

            for (int target = 0; target < battle.PieceCount; target++)
            {
                yield return BattleCommand.Strike(piece, target);
            }

            for (int column = 0; column < battle.Setup.Map.Columns; column++)
            {
                for (int row = 0; row < battle.Setup.Map.Rows; row++)
                {
                    yield return BattleCommand.Go(piece, new GridPlace(column, row));
                }
            }
        }
    }

    private static Battle Play(int number, Action<BattleCommand> report, int mostCommands = MostCommands)
    {
        Battle battle = new(RandomBattles.Create(number));
        Battle before = battle.Copy();
        Battle copy = battle.Copy();
        BattleRules rules = new(battle.Setup);
        List<BattleCommand> commands = [];
        Random random = new(number);

        for (int step = 0; step < mostCommands && battle.Winner is null; step++)
        {
            rules.ListCommands(battle, commands);
            BattleCommand command = Choose(commands, random);
            BlowResult? foreseen = command.Kind == CommandKind.Strike
                ? rules.Foresee(battle, command.Piece, battle.GetPiece(command.Piece).Place, command.Target)
                : null;
            before.CopyFrom(battle);
            copy.CopyFrom(battle);

            rules.Do(copy, command);
            Assert.True(battle.IsSameAs(before), $"In battle {number}, a copy changed its original with {command}.");

            rules.Do(battle, command);
            Assert.True(battle.IsSameAs(copy), $"In battle {number}, {command} did something else to a copy.");

            AssertIsPossible(battle);
            AssertDidWhatItSays(before, battle, command, foreseen);
            report(command);
        }

        return battle;
    }

    /// <summary>Going and striking are chosen more often than the rest, or most battles would only be finished turns.</summary>
    private static BattleCommand Choose(List<BattleCommand> commands, Random random)
    {
        BattleCommand[] strikes = [.. commands.Where(command => command.Kind == CommandKind.Strike)];
        BattleCommand[] others = [.. commands.Where(command => command.Kind is not (CommandKind.Strike or CommandKind.Go))];
        return strikes.Length > 0 && random.Next(3) > 0 ? strikes[random.Next(strikes.Length)]
            : random.Next(3) == 0 ? others[random.Next(others.Length)]
            : commands[random.Next(commands.Count)];
    }

    /// <summary>Nobody shares a tile or stands in a wall, and the battle knows who stands where.</summary>
    private static void AssertIsPossible(Battle battle)
    {
        BattleMap map = battle.Setup.Map;
        int[] standing = [.. Enumerable.Repeat(Battle.Nobody, map.Columns * map.Rows)];

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            PieceState state = battle.GetPiece(piece);
            Assert.InRange(state.Hearts, 0, battle.GetKind(piece).Hearts);

            if (state.IsOut)
            {
                continue;
            }

            int size = battle.GetKind(piece).Size;

            for (int column = state.Place.Column; column < state.Place.Column + size; column++)
            {
                for (int row = state.Place.Row; row < state.Place.Row + size; row++)
                {
                    GridPlace tile = new(column, row);
                    Assert.False(map.IsClosed(tile), $"{piece} stands in a wall at {tile}.");
                    Assert.True(standing[map.GetIndex(tile)] == Battle.Nobody, $"{piece} shares {tile}.");
                    standing[map.GetIndex(tile)] = piece;
                }
            }
        }

        for (int index = 0; index < standing.Length; index++)
        {
            Assert.Equal(standing[index], battle.FindPieceAt(new GridPlace(index % map.Columns, index / map.Columns)));
        }
    }

    private static void AssertDidWhatItSays(Battle before, Battle after, BattleCommand command, BlowResult? foreseen)
    {
        for (int piece = 0; piece < after.PieceCount; piece++)
        {
            PieceState old = before.GetPiece(piece);
            PieceState current = after.GetPiece(piece);

            if (command.Kind == CommandKind.Strike && piece == command.Target && foreseen is BlowResult blow)
            {
                Assert.Equal(old.Hearts - blow.Hearts, current.Hearts);
                Assert.Equal(blow.PushedTo ?? old.Place, current.Place);
                Assert.Equal(blow.IsOut, current.IsOut);
            }
            else if (command.Kind is CommandKind.Go or CommandKind.TakeBack && piece == command.Piece)
            {
                Assert.Equal(old.Hearts, current.Hearts);
                Assert.Equal(command.Kind == CommandKind.Go ? command.Place : old.PlaceBefore, current.Place);
            }
            else
            {
                Assert.Equal((old.Place, old.Hearts), (current.Place, current.Hearts));
            }
        }

        if (command.Kind == CommandKind.Go)
        {
            AssertIsNotTooFar(before, command);
        }
    }

    private static void AssertIsNotTooFar(Battle before, BattleCommand go)
    {
        BattleMap map = before.Setup.Map;
        PieceKind kind = before.GetKind(go.Piece);
        int[,] steps = SimpleWays.Find(map.Columns, map.Rows, GetSteps, before.GetPiece(go.Piece).Place, kind.Size);
        Assert.InRange(steps[go.Place.Column, go.Place.Row], 1, kind.Steps);

        int GetSteps(int column, int row)
        {
            GridPlace tile = new(column, row);
            int there = before.FindPieceAt(tile);
            return there != Battle.Nobody && before.GetSide(there) != before.GetSide(go.Piece)
                ? GridWays.Closed
                : map.GetGround(tile).Steps;
        }
    }
}
