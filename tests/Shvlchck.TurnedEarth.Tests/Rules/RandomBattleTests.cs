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
        int[] stopped = new int[Enum.GetValues<ChargeStop>().Length];
        int largePieces = 0;
        int wonBattles = 0;
        int held = 0;
        int closedHoles = 0;
        int newcomers = 0;

        Parallel.For(0, BattleCount, number =>
        {
            Battle end = Play(number, (command, foreseen) =>
            {
                Interlocked.Increment(ref doneByKind[(int)command.Kind]);
                Interlocked.Increment(ref stopped[(int)foreseen.Blow.StoppedBy]);
                Interlocked.Add(ref held, foreseen.Blow.IsHeld ? 1 : 0);
                Interlocked.Add(ref closedHoles, foreseen.Digging.ClosesHole ? 1 : 0);
            });
            Interlocked.Add(ref largePieces, end.Setup.Pieces.Count(piece => piece.Kind.Size == 2));
            Interlocked.Add(ref wonBattles, end.Winner is null ? 0 : 1);
            Interlocked.Add(ref newcomers, Enumerable.Range(0, end.PieceCount).Count(
                piece => end.Setup.Pieces[piece].ComesInRound is not null && end.GetPiece(piece).IsHere));
        });

        // Without this, battles in which nothing happens would pass too.
        Assert.All(doneByKind, count => Assert.True(count > 500, $"Of some kind of command there were only {count}."));
        Assert.All(stopped, count => Assert.True(count > 100, $"One thing stopped a charge only {count} times."));
        Assert.True(largePieces > 1000 && wonBattles > 500, $"{largePieces} large ones, {wonBattles} won battles.");
        Assert.True(held > 50 && closedHoles > 50 && newcomers > 500, $"{held} pushed into a ditch, {closedHoles} closed holes, {newcomers} newcomers.");
    }

    [Fact]
    public void TheSameCommandsEndTheSameWay()
    {
        Parallel.For(0, BattleCount / 4, number =>
        {
            List<BattleCommand> commands = [];
            Battle first = Play(number, (command, _) => commands.Add(command));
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
        Parallel.For(0, 400, number =>
        {
            Battle battle = Play(number, (_, _) => { }, mostCommands: number % 30);
            BattleRules rules = new(battle.Setup);
            List<BattleCommand> listed = [];
            rules.ListCommands(battle, listed);

            BattleCommand[] allowed = [.. ListEveryCommand(battle).Where(command => rules.Check(battle, command) == Refusal.None)];

            Assert.Equal(listed.Count, listed.Distinct().Count());
            Assert.Equal(allowed.ToHashSet(), listed.ToHashSet());
        });
    }

    /// <summary>
    /// Something changes where a side sees nothing. Then its view stays the same, and also everything that the rules allow and
    /// foresee for it. Otherwise it could find out by trying what is there.
    /// </summary>
    [Fact]
    public void WhatASideCannotSeeNeverChangesWhatItKnowsOrCanDo()
    {
        int changes = 0;

        Parallel.For(0, 1500, half =>
        {
            int number = (half * 2) + 1;
            Battle battle = Play(number, (_, _) => { }, mostCommands: half % 40);

            foreach (Side side in Enum.GetValues<Side>())
            {
                Battle changed = battle.Copy();
                Interlocked.Add(ref changes, ChangeWhatIsHidden(changed, side, new Random(number)));

                Assert.True(new SideView(battle, side).IsSameAs(new SideView(changed, side)), $"In battle {number}, the {side} noticed something.");

                if (battle.Turn == side && battle.Winner is null && changed.Winner is null)
                {
                    Assert.Equal(DescribeWhatIsPossible(battle), DescribeWhatIsPossible(changed));
                }
            }
        });

        Assert.True(changes > 3000, $"Only {changes} things were changed.");
    }

    /// <summary>
    /// Whoever is struck in the next turn of the others by the first of them who does something stood on a marked tile, as long as
    /// that one was in sight and the ground was too.
    /// </summary>
    [Fact]
    public void WhoeverIsStruckNextStoodInDanger()
    {
        int blows = 0;

        Parallel.For(0, 1500, number =>
        {
            Battle battle = Play(number, (_, _) => { }, mostCommands: number % 40);

            if (battle.Winner is not null)
            {
                return;
            }

            SideView view = new(battle, battle.Turn);
            BattleRules rules = new(battle.Setup);
            Battle next = battle.Copy();
            rules.Do(next, BattleCommand.EndTurn);

            if (next.Turn != battle.Turn.GetOther() || !IsUpToDate(view, battle))
            {
                return;
            }

            bool[] marks = new bool[view.Columns * view.Rows];

            foreach (SeenPiece piece in view.Pieces)
            {
                if (piece.Side == view.Side || BattleRules.CheckPiece(next, piece.Number) != Refusal.None)
                {
                    continue;
                }

                new DangerFinder(view.Columns, view.Rows).Find(view, piece.Number, marks);

                foreach (int target in ListTargets(rules, next, piece.Number))
                {
                    Interlocked.Increment(ref blows);
                    GridArea area = next.GetArea(target);
                    Assert.True(
                        Enumerable.Range(0, area.TileCount).Any(index => marks[battle.Setup.Map.GetIndex(area.GetTile(index))]),
                        $"In battle {number}, {piece.Number} can strike {target}, who stood on no marked tile.");
                }
            }
        });

        Assert.True(blows > 1000, $"There were only {blows} blows.");
    }

    /// <summary>
    /// Whatever could be reached at first can still be reached after a lot of digging, by somebody with the fewest steps that anybody
    /// can have. They see only one tile far.
    /// </summary>
    [Fact]
    public void DiggingNeverClosesAWay()
    {
        int dugTiles = 0;

        Parallel.For(0, 600, number =>
        {
            Random random = new(number);
            BattleMap map = RandomBattles.CreateMap(random);
            GridPlace[] open = [.. Enumerable.Range(0, map.Columns * map.Rows)
                .Select(index => new GridPlace(index % map.Columns, index / map.Columns))
                .Where(tile => !map.IsClosed(tile))];
            BattleNumbers numbers = new(1, 1, 1, 1, HeapSteps: 3);
            PieceKind walker = new("walker", "Walker", 1, 5, Steps: 3, Sight: 1, new Blow("strike", 1, Pushes: false));

            if (open.Length < 2)
            {
                return;
            }

            // The other one stands still and out of the way, because the battle needs two sides.
            Battle battle = new(new BattleSetup(
                map,
                [
                    new BattlePiece("Walker", walker, Side.Villagers, open[0]),
                    new BattlePiece("Other", walker, Side.Raiders, open[^1]),
                ],
                numbers) { HasHiddenAreas = true });
            HashSet<GridPlace> atFirst = FindEverythingWithinReach(battle, open[0]);

            foreach (GridPlace tile in open.Where(tile => battle.FindPieceAt(tile) == Battle.Nobody))
            {
                battle.SetEarth(tile, (Earth)random.Next(-1, 2));
                Interlocked.Add(ref dugTiles, battle.GetEarth(tile) == Earth.Level ? 0 : 1);
            }

            battle.LookAround();
            Assert.Equal(atFirst, FindEverythingWithinReach(battle, open[0]));
        });

        Assert.True(dugTiles > 5000, $"Only {dugTiles} tiles were dug up or covered.");
    }

    private static HashSet<GridPlace> FindEverythingWithinReach(Battle battle, GridPlace start)
    {
        Battle trial = battle.Copy();
        BattleRules rules = new(battle.Setup);
        HashSet<GridPlace> reached = [start];
        Queue<GridPlace> waiting = new([start]);
        List<GridPlace> places = [];

        while (waiting.TryDequeue(out GridPlace from))
        {
            trial.MoveTo(0, from);
            trial.LookAround();
            rules.ListPlaces(trial, 0, places);

            foreach (GridPlace place in places.Where(reached.Add))
            {
                waiting.Enqueue(place);
            }
        }

        return reached;
    }

    private static IEnumerable<BattleCommand> ListEveryCommand(Battle battle)
    {
        yield return BattleCommand.EndTurn;
        GridPlace[] tiles = [.. Enumerable.Range(0, battle.Setup.Map.Columns * battle.Setup.Map.Rows)
            .Select(index => new GridPlace(index % battle.Setup.Map.Columns, index / battle.Setup.Map.Columns))];

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            yield return BattleCommand.Finish(piece);
            yield return BattleCommand.TakeBack(piece);

            for (int target = 0; target < battle.PieceCount; target++)
            {
                yield return BattleCommand.Strike(piece, target);
                yield return BattleCommand.Feed(piece, target);
                yield return BattleCommand.Whistle(piece, target);
            }

            foreach (GridPlace tile in tiles)
            {
                yield return BattleCommand.Go(piece, tile);
            }

            // Only tiles near them can be allowed, and all pairs of the map would take too long.
            GridPlace place = battle.GetPiece(piece).Place;
            GridPlace[] near = [.. tiles.Where(tile => tile.GetStepsTo(place) <= 6)];

            foreach (GridPlace tile in near)
            {
                foreach (GridPlace onto in near)
                {
                    yield return BattleCommand.Dig(piece, tile, onto);
                }
            }
        }
    }

    /// <summary>Lists whom somebody can strike in this turn, from where they stand and from everywhere they can go.</summary>
    private static HashSet<int> ListTargets(BattleRules rules, Battle battle, int piece)
    {
        List<GridPlace> places = [];
        HashSet<int> targets = [];
        rules.ListPlaces(battle, piece, places);
        Battle trial = battle.Copy();

        foreach (GridPlace place in places.Prepend(battle.GetPiece(piece).Place))
        {
            trial.CopyFrom(battle);

            if (place != battle.GetPiece(piece).Place)
            {
                rules.Do(trial, BattleCommand.Go(piece, place));
            }

            targets.UnionWith(Enumerable.Range(0, battle.PieceCount).Where(target =>
                rules.Check(trial, BattleCommand.Strike(piece, target)) == Refusal.None
                && Blows.Foresee(trial, piece, place, target).StoppedBy == ChargeStop.Nothing));
        }

        return targets;
    }

    /// <summary>Says whether nothing has changed on the tiles that a side only remembers.</summary>
    private static bool IsUpToDate(SideView view, Battle battle)
    {
        return Enumerable.Range(0, view.Columns * view.Rows)
            .Select(index => new GridPlace(index % view.Columns, index / view.Columns))
            .All(tile => view.GetTile(tile).Earth == battle.GetEarth(tile));
    }

    /// <summary>Changes the ground where a side sees nothing, and whoever of the others it does not see.</summary>
    /// <returns>How many things were changed.</returns>
    private static int ChangeWhatIsHidden(Battle battle, Side side, Random random)
    {
        BattleMap map = battle.Setup.Map;
        int changes = 0;

        for (int index = 0; index < map.Columns * map.Rows; index++)
        {
            GridPlace tile = new(index % map.Columns, index / map.Columns);

            // Nobody can change the tile that somebody wants to go back to without being seen there in the same turn.
            bool isOldPlace = Enumerable.Range(0, battle.PieceCount).Any(
                piece => new GridArea(battle.GetPiece(piece).PlaceBefore, battle.GetKind(piece).Size).Contains(tile));

            if (!battle.Sees(side, tile) && !map.IsClosed(tile) && !battle.IsHole(tile) && !isOldPlace && random.Next(2) == 0)
            {
                battle.SetEarth(tile, (Earth)random.Next(-1, 2));
                changes++;
            }
        }

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            if (battle.GetSide(piece) != side && battle.GetPiece(piece).IsHere && !battle.SeesPiece(side, piece))
            {
                battle.Change(piece, battle.GetPiece(piece) with { Hearts = random.Next(1, 9), TurnsDazed = random.Next(3), UsesLeft = random.Next(4) });
                changes++;
            }
        }

        battle.LookAround();
        return changes;
    }

    private static List<string> DescribeWhatIsPossible(Battle battle)
    {
        List<BattleCommand> commands = [];
        new BattleRules(battle.Setup).ListCommands(battle, commands);
        return [.. commands.Select(command => $"{command} {Foresee(battle, command)}")];
    }

    /// <summary>Asks the rules what a command will do, in the same way as the game does for the player.</summary>
    private static Foreseen Foresee(Battle battle, BattleCommand command)
    {
        return command.Kind switch
        {
            CommandKind.Strike => new Foreseen
            {
                Blow = Blows.Foresee(battle, command.Piece, battle.GetPiece(command.Piece).Place, command.Target),
            },
            CommandKind.Dig => new Foreseen { Digging = Specials.ForeseeDig(battle, command.Place, command.Onto) },
            CommandKind.Feed => new Foreseen { HeartsBack = Specials.ForeseeFeed(battle, command.Piece, command.Target) },
            _ => default,
        };
    }

    private static Battle Play(int number, Action<BattleCommand, Foreseen> report, int mostCommands = MostCommands)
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
            Foreseen foreseen = Foresee(battle, command);
            before.CopyFrom(battle);
            copy.CopyFrom(battle);

            rules.Do(copy, command);
            Assert.True(battle.IsSameAs(before), $"In battle {number}, a copy changed its original with {command}.");

            rules.Do(battle, command);
            Assert.True(battle.IsSameAs(copy), $"In battle {number}, {command} did something else to a copy.");

            AssertIsPossible(battle);
            AssertDidWhatItSays(before, battle, command, foreseen);
            report(command, foreseen);
        }

        return battle;
    }

    /// <summary>What is rare is chosen more often, or most battles would only be ways and finished turns.</summary>
    private static BattleCommand Choose(List<BattleCommand> commands, Random random)
    {
        BattleCommand[] strikes = [.. commands.Where(command => command.Kind == CommandKind.Strike)];
        BattleCommand[] specials = [.. commands.Where(command => command.Kind is CommandKind.Dig or CommandKind.Feed or CommandKind.Whistle)];
        BattleCommand[] others = [.. commands.Where(command => command.Kind is CommandKind.Finish or CommandKind.TakeBack or CommandKind.EndTurn)];
        return strikes.Length > 0 && random.Next(3) > 0 ? strikes[random.Next(strikes.Length)]
            : specials.Length > 0 && random.Next(3) == 0 ? specials[random.Next(specials.Length)]
            : random.Next(3) == 0 ? others[random.Next(others.Length)]
            : commands[random.Next(commands.Count)];
    }

    /// <summary>Nobody shares a tile or stands in a wall, the battle knows who stands where, and each side knows what it sees.</summary>
    private static void AssertIsPossible(Battle battle)
    {
        BattleMap map = battle.Setup.Map;
        int[] standing = [.. Enumerable.Repeat(Battle.Nobody, map.Columns * map.Rows)];

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            PieceState state = battle.GetPiece(piece);
            Assert.InRange(state.Hearts, 0, battle.GetKind(piece).Hearts);
            Assert.False(state.IsWaiting && !battle.HasOpenHole(state.Place), $"{piece} waits where there is no hole.");

            if (!state.IsHere)
            {
                continue;
            }

            GridArea area = battle.GetArea(piece);

            for (int index = 0; index < area.TileCount; index++)
            {
                GridPlace tile = area.GetTile(index);
                Assert.False(map.IsClosed(tile), $"{piece} stands in a wall at {tile}.");
                Assert.True(standing[map.GetIndex(tile)] == Battle.Nobody, $"{piece} shares {tile}.");
                Assert.True(battle.Sees(battle.GetSide(piece), tile), $"{piece} does not see where they stand.");
                standing[map.GetIndex(tile)] = piece;
            }
        }

        for (int index = 0; index < standing.Length; index++)
        {
            GridPlace tile = new(index % map.Columns, index / map.Columns);
            Assert.Equal(standing[index], battle.FindPieceAt(tile));
            Assert.InRange(battle.GetEarth(tile), Earth.Ditch, Earth.Heap);
            Assert.False(map.IsClosed(tile) && battle.GetEarth(tile) != Earth.Level, $"Somebody dug at {tile}, which is closed.");

            foreach (TileMemory memory in (TileMemory[])[battle.GetMemory(Side.Villagers, tile), battle.GetMemory(Side.Raiders, tile)])
            {
                Assert.True(memory.IsSeen || battle.Setup.HasHiddenAreas);
                Assert.True(!memory.IsSeen || (memory.WasSeen && memory.Earth == battle.GetEarth(tile) && memory.IsHoleClosed == battle.IsHoleClosed(index)));
            }
        }
    }

    private static void AssertDidWhatItSays(Battle before, Battle after, BattleCommand command, in Foreseen foreseen)
    {
        for (int piece = 0; piece < after.PieceCount; piece++)
        {
            PieceState old = before.GetPiece(piece);
            PieceState current = after.GetPiece(piece);
            (GridPlace place, int hearts) = FindExpected(before, piece, command, foreseen);
            Assert.Equal((place, hearts), (current.Place, current.Hearts));

            // Somebody comes out of a hole only when a round begins.
            Assert.True(old.IsWaiting == current.IsWaiting || current.IsOut || after.Round > before.Round);

            if (after.Turn == before.Turn && after.Round == before.Round)
            {
                AssertStatesAreExpected(before, after, piece, command, foreseen.Blow);
            }
        }

        AssertEarthIsExpected(before, after, command, foreseen);

        if (command.Kind == CommandKind.Go)
        {
            AssertIsNotTooFar(before, command);
        }
    }

    private static (GridPlace Place, int Hearts) FindExpected(Battle before, int piece, BattleCommand command, in Foreseen foreseen)
    {
        PieceState old = before.GetPiece(piece);

        if (piece == command.Target)
        {
            return (foreseen.Blow.PushedTo ?? old.Place, old.Hearts - foreseen.Blow.Hearts + foreseen.HeartsBack);
        }

        if (piece == command.Piece)
        {
            return command.Kind switch
            {
                CommandKind.Go => (command.Place, old.Hearts),
                CommandKind.TakeBack => (old.PlaceBefore, old.Hearts),
                CommandKind.Strike => (foreseen.Blow.StrikerGoesTo ?? old.Place, old.Hearts),
                _ => (old.Place, old.Hearts),
            };
        }

        return foreseen.Digging.ClosesHole && old.IsWaiting && old.Place == command.Onto ? (old.Place, 0) : (old.Place, old.Hearts);
    }

    private static void AssertStatesAreExpected(Battle before, Battle after, int piece, BattleCommand command, in BlowResult blow)
    {
        PieceState old = before.GetPiece(piece);
        PieceState current = after.GetPiece(piece);
        bool isStruck = command.Kind == CommandKind.Strike && piece == command.Target;
        bool isDazedNow = piece == command.Piece && blow.StoppedBy != ChargeStop.Nothing;
        Assert.Equal(old.IsHeld || (isStruck && blow.IsHeld), current.IsHeld);
        Assert.Equal(old.IsDazed || isDazedNow, current.IsDazed);
        Assert.Equal(isStruck ? Math.Max(old.StepsTaken, blow.StepsTaken) : old.StepsTaken, current.StepsTaken);
    }

    private static void AssertEarthIsExpected(Battle before, Battle after, BattleCommand command, in Foreseen foreseen)
    {
        BattleMap map = before.Setup.Map;
        int moved = 0;
        int flattened = 0;

        for (int index = 0; index < map.Columns * map.Rows; index++)
        {
            GridPlace tile = new(index % map.Columns, index / map.Columns);
            Earth old = before.GetEarth(tile);
            Earth current = after.GetEarth(tile);
            moved += current - old;

            if (command.Kind == CommandKind.Dig && (tile == command.Place || tile == command.Onto))
            {
                Assert.Equal(tile == command.Place ? foreseen.Digging.Dug : foreseen.Digging.Covered, current);
            }
            else if (old != current)
            {
                Assert.Equal((Earth.Heap, Earth.Level, ChargeStop.Heap), (old, current, foreseen.Blow.StoppedBy));
                flattened++;
            }
        }

        // Digging moves earth, and only a charge makes some disappear.
        Assert.Equal(-flattened, moved);
        Assert.Equal(foreseen.Blow.StoppedBy == ChargeStop.Heap, flattened > 0);
    }

    private static void AssertIsNotTooFar(Battle before, BattleCommand go)
    {
        BattleMap map = before.Setup.Map;
        PieceKind kind = before.GetKind(go.Piece);
        int[,] steps = SimpleWays.Find(map.Columns, map.Rows, GetSteps, before.GetPiece(go.Piece).Place, kind.Size);

        // This way of counting knows no ditches, so it can only find shorter ways.
        Assert.InRange(steps[go.Place.Column, go.Place.Row], 1, kind.Steps - before.GetPiece(go.Piece).StepsTaken);

        int GetSteps(int column, int row)
        {
            GridPlace tile = new(column, row);
            int there = before.FindPieceAt(tile);
            Side side = before.GetSide(go.Piece);
            int ground = map.GetGround(tile).Steps;
            return !before.Sees(side, tile) || ground < 0 || (there != Battle.Nobody && before.GetSide(there) != side) ? GridWays.Closed
                : before.GetEarth(tile) == Earth.Heap ? Math.Max(ground, before.Setup.Numbers.HeapSteps)
                : ground;
        }
    }

    /// <summary>What the rules say before a command is done.</summary>
    private readonly record struct Foreseen
    {
        public BlowResult Blow { get; init; }

        public DigResult Digging { get; init; }

        public int HeartsBack { get; init; }
    }
}
