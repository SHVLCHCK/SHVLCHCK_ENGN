// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>
/// Makes small battles from a drawing. A letter is somebody on easy ground: capital letters are villagers, and small ones are raiders.
/// The other characters are:
/// <list type="bullet">
/// <item><c>.</c> takes one step and can be dug up, and <c>=</c> takes one step and cannot</item>
/// <item><c>,</c> takes two steps and can be dug up</item>
/// <item><c>#</c> is a wall, and <c>~</c> is closed too, but hides nothing</item>
/// <item><c>-</c> is a ditch, and <c>^</c> is a heap</item>
/// <item><c>*</c> is a hole</item>
/// </list>
/// </summary>
internal static class DrawnBattle
{
    private const int HeapSteps = 3;

    private static readonly GroundKind Easy = new("easy", "easy ground", 1, IsSoft: true);
    private static readonly GroundKind Hard = new("hard", "hard ground", 1);
    private static readonly GroundKind Slow = new("slow", "slow ground", 2, IsSoft: true);
    private static readonly GroundKind Wall = new("wall", "wall", GridWays.Closed, Hides: true);
    private static readonly GroundKind Water = new("water", "water", GridWays.Closed);

    /// <summary>Begins a battle in which nothing is hidden.</summary>
    /// <param name="drawing">The map, from the top to the bottom. For somebody larger than one tile, the letter is the lower left one.</param>
    /// <param name="kinds">What the people do, in the order of their numbers. The key of a kind is its letter.</param>
    public static Battle Create(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        return Begin(drawing, CreateSetup(drawing, kinds));
    }

    /// <summary>Begins a battle in which each side knows only what it sees.</summary>
    public static Battle CreateHidden(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        return Begin(drawing, CreateSetup(drawing, kinds) with { HasHiddenAreas = true });
    }

    /// <summary>Begins a battle with a setup that was changed after <see cref="CreateSetup"/>.</summary>
    public static Battle Begin(string drawing, BattleSetup setup)
    {
        Battle battle = new(setup);

        foreach ((GridPlace tile, char character) in ReadDrawing(drawing))
        {
            if (character is '-' or '^')
            {
                battle.SetEarth(tile, character == '-' ? Earth.Ditch : Earth.Heap);
            }
        }

        battle.LookAround();
        return battle;
    }

    public static BattleSetup CreateSetup(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        (GridPlace Tile, char Character)[] tiles = [.. ReadDrawing(drawing)];
        List<BattlePiece> pieces = [];
        int fewestSteps = HeapSteps;

        foreach (PieceKind kind in kinds)
        {
            GridPlace start = tiles.First(tile => tile.Character == kind.Key[0]).Tile;
            pieces.Add(new BattlePiece(kind.Name, kind, char.IsUpper(kind.Key[0]) ? Side.Villagers : Side.Raiders, start));

            // Whoever can go must be able to climb a heap, also in a test about somebody with one step.
            fewestSteps = kind.Steps > 0 ? Math.Min(fewestSteps, kind.Steps) : fewestSteps;
        }

        BattleMap map = new(tiles.Max(tile => tile.Tile.Column) + 1, [.. tiles.Select(tile => GetGround(tile.Character))]);
        BattleNumbers numbers = new(HeartsForPushAgainst: 1, HeartsForDaze: 1, TurnsDazed: 1, TurnsHeld: 1, HeapSteps: fewestSteps);
        return new BattleSetup(map, pieces, numbers) { Holes = [.. tiles.Where(tile => tile.Character == '*').Select(tile => tile.Tile)] };
    }

    /// <summary>Describes somebody for a drawing.</summary>
    public static PieceKind Somebody(
        string letter, int size = 1, int hearts = 5, int steps = 3, int strikes = 2, bool pushes = false, int sight = GridSight.MostDistance)
    {
        return new PieceKind(letter, letter, size, hearts, steps, sight, new Blow("strike", strikes, pushes));
    }

    public static PieceKind Thrower(string letter, int reach = 3, int stepsTaken = 0, int sight = GridSight.MostDistance)
    {
        PieceKind kind = Somebody(letter, strikes: 1, sight: sight);
        return kind with { Blow = kind.Blow with { Way = BlowWay.Throw, Reach = reach, StepsTaken = stepsTaken } };
    }

    public static PieceKind Charger(string letter, int reach = 5, int steps = 3, int sight = GridSight.MostDistance)
    {
        PieceKind kind = Somebody(letter, steps: steps, pushes: true, sight: sight);
        return kind with { Blow = kind.Blow with { Way = BlowWay.Charge, Reach = reach } };
    }

    /// <summary>Describes a badger. Without other stages it never gets angrier.</summary>
    public static PieceKind Badger(string letter = "b", int turnsStuck = 1, int sight = GridSight.MostDistance, params BadgerStage[] stages)
    {
        BadgerStage[] all = stages.Length > 0 ? stages : [new BadgerStage(Hearts: 12, ChargeSteps: 6, BurrowSteps: 8, LeavesCloud: false)];
        ChoosingNumbers choosing = new(
            HeartTaken: 50, SomebodyOut: 100, HeartOfFriend: 25, FriendNear: 30, NearSteps: 3, StepAway: 10, DitchInTheWay: 300, AlmostEqual: 0);
        return new PieceKind(letter, letter, Size: 2, all[0].Hearts, Steps: 0, sight, new Blow("", 0, Pushes: false))
        {
            Badger = new BadgerKind(HeartsForCharge: 3, HeartsForBurst: 2, turnsStuck, all, new CloudNumbers(Hearts: 1, Reach: 1, Rounds: 2), choosing),
        };
    }

    public static PieceKind Digger(string letter, int steps = 4, int sight = GridSight.MostDistance)
    {
        return Somebody(letter, steps: steps, sight: sight) with { Special = new Special(SpecialKind.Dig, "dig") };
    }

    public static PieceKind Feeder(string letter)
    {
        return Somebody(letter) with { Special = new Special(SpecialKind.Feed, "cake") { Hearts = 2, Uses = 2 } };
    }

    public static PieceKind Whistler(string letter)
    {
        return Somebody(letter) with { Special = new Special(SpecialKind.Whistle, "whistle") { Rounds = 2 } };
    }

    /// <summary>Reads the tiles of a drawing, row after row, beginning with the lowest row.</summary>
    private static IEnumerable<(GridPlace Tile, char Character)> ReadDrawing(string drawing)
    {
        string[] rows = [.. drawing.ReplaceLineEndings("\n").Split('\n').Reverse()];
        return from row in rows.Index()
               from tile in row.Item.Index()
               select (new GridPlace(tile.Index, row.Index), tile.Item);
    }

    private static GroundKind GetGround(char character)
    {
        return character switch
        {
            '=' => Hard,
            ',' => Slow,
            '#' => Wall,
            '~' => Water,
            _ => Easy,
        };
    }
}
