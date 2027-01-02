// 270101_code
// 270101_documentation
namespace Shvlchck.Cards;

/// <summary>A move with who could see the card before and after it, so that each side is told only what it may know.</summary>
internal readonly record struct WrittenMove(int From, int FromIndex, CardSight SightBefore, int To, int ToIndex, CardSight SightAfter);

/// <summary>The last moves on a table. It always needs the same memory, so a game can go on for days.</summary>
internal sealed class MoveLog(int length)
{
    private static long lastHistory;

    private readonly WrittenMove[] moves = new WrittenMove[length];

    /// <summary>
    /// A number that only this row of moves has, and the copies of it. A table that was filled anew gets another one, because its moves are
    /// counted from 0 again and could look like the old ones.
    /// </summary>
    public long History { get; private set; } = CreateHistory();

    /// <summary>How many moves there were since the table was made or filled anew, also those that are forgotten.</summary>
    public int Count { get; private set; }

    /// <summary>The number of the oldest move that is not forgotten.</summary>
    public int Oldest => Math.Max(0, Count - moves.Length);

    public WrittenMove this[int number] => moves[number % moves.Length];

    public MoveLog CreateEmptyCopy()
    {
        return new MoveLog(moves.Length);
    }

    public void Add(in WrittenMove move)
    {
        moves[Count % moves.Length] = move;
        Count++;
    }

    /// <summary>Takes over the moves that another log of the same length has, and this one does not have yet.</summary>
    public void CatchUp(MoveLog other)
    {
        Count = other.History == History ? Count : 0;
        History = other.History;

        for (int number = Math.Max(Count, other.Oldest); number < other.Count; number++)
        {
            moves[number % moves.Length] = other[number];
        }

        Count = other.Count;
    }

    public void Clear()
    {
        Count = 0;
        History = CreateHistory();
    }

    private static long CreateHistory()
    {
        return Interlocked.Increment(ref lastHistory);
    }
}
