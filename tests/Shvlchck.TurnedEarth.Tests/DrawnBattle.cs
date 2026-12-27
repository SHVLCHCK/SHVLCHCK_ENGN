// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests;

/// <summary>
/// Makes small battles from a drawing: <c>.</c> takes one step, <c>,</c> takes two, <c>#</c> is closed, and a letter is somebody on
/// ground that takes one step. Capital letters are villagers, and small ones are raiders.
/// </summary>
internal static class DrawnBattle
{
    private static readonly GroundKind Easy = new("easy", "easy ground", 1);
    private static readonly GroundKind Slow = new("slow", "slow ground", 2);
    private static readonly GroundKind Wall = new("wall", "wall", GridWays.Closed);

    /// <summary>Begins a battle.</summary>
    /// <param name="drawing">The map, from the top to the bottom. For somebody larger than one tile, the letter is the lower left one.</param>
    /// <param name="kinds">What the people do, in the order of their numbers. The key of a kind is its letter.</param>
    public static Battle Create(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        string[] rows = [.. drawing.ReplaceLineEndings("\n").Split('\n').Reverse()];
        IEnumerable<GroundKind> tiles = rows.SelectMany(row => row).Select(character => character switch
        {
            ',' => Slow,
            '#' => Wall,
            _ => Easy,
        });
        List<BattlePiece> pieces = [];

        foreach (PieceKind kind in kinds)
        {
            int row = Array.FindIndex(rows, text => text.Contains(kind.Key, StringComparison.Ordinal));
            GridPlace start = new(rows[row].IndexOf(kind.Key, StringComparison.Ordinal), row);
            pieces.Add(new BattlePiece(kind.Name, kind, char.IsUpper(kind.Key[0]) ? Side.Villagers : Side.Raiders, start));
        }

        return new Battle(new BattleSetup(new BattleMap(rows[0].Length, [.. tiles]), pieces, HeartsForPushAgainst: 1));
    }

    /// <summary>Describes somebody for a drawing.</summary>
    public static PieceKind Somebody(string letter, int size = 1, int hearts = 5, int steps = 3, int strikes = 2, bool pushes = false)
    {
        return new PieceKind(letter, letter, size, hearts, steps, new Blow("strike", strikes, pushes));
    }
}
