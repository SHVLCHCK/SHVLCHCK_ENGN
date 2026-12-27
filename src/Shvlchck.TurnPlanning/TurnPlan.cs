// 261227_code
// 261227_documentation
namespace Shvlchck.TurnPlanning;

/// <summary>
/// A turn that a <see cref="TurnPlanner{TSituation, TMove}"/> has found. The planner uses it again for its next turn, so copy the moves
/// before you call <see cref="TurnPlanner{TSituation, TMove}.Begin"/> once more.
/// </summary>
/// <typeparam name="TSituation">One situation of the game.</typeparam>
/// <typeparam name="TMove">One part of a turn.</typeparam>
public sealed class TurnPlan<TSituation, TMove>
    where TSituation : class
{
    private readonly List<TMove> moves = [];
    private readonly List<TMove> answer = [];

    /// <param name="situation">Room for the situation after the moves.</param>
    internal TurnPlan(TSituation situation)
    {
        Situation = situation;
    }

    /// <summary>Gets the moves of the turn, in their order.</summary>
    public IReadOnlyList<TMove> Moves => moves;

    /// <summary>Gets the best answer of the other side that was found. It is empty when none was looked for.</summary>
    public IReadOnlyList<TMove> Answer => answer;

    /// <summary>Gets the situation after the moves, and after the answer when there is one.</summary>
    public TSituation Situation { get; private set; }

    /// <summary>Gets how good this situation is for whoever makes the plan.</summary>
    public int Score { get; private set; }

    /// <summary>The key of the situation after the moves.</summary>
    internal ulong Key { get; private set; }

    /// <summary>Gets whether the answer of the other side is part of the score.</summary>
    public bool IsAnswered { get; private set; }

    /// <summary>Becomes a turn without any move yet.</summary>
    internal void Begin(int score, ulong key)
    {
        moves.Clear();
        SetScore(score, key);
    }

    /// <summary>Becomes the same as another plan, but for the situation, which is copied apart from this.</summary>
    internal void TakeOver(TurnPlan<TSituation, TMove> other)
    {
        moves.Clear();
        moves.AddRange(other.moves);
        SetScore(other.Score, other.Key);
    }

    /// <summary>Becomes another plan with one more move. The situation is set already.</summary>
    internal void Extend(TurnPlan<TSituation, TMove> beginning, TMove move, int score, ulong key)
    {
        moves.Clear();
        moves.AddRange(beginning.moves);
        moves.Add(move);
        SetScore(score, key);
    }

    /// <summary>Takes a new situation, and gives the old one back so that it can be used again.</summary>
    internal TSituation SwapSituation(TSituation newSituation)
    {
        TSituation old = Situation;
        Situation = newSituation;
        return old;
    }

    /// <summary>Remembers the answer of the other side, and how good the situation is after it.</summary>
    internal void SetAnswer(IReadOnlyList<TMove> answerMoves, int score)
    {
        answer.Clear();

        // A loop over the numbers makes no garbage, which adding an interface at once would.
        for (int index = 0; index < answerMoves.Count; index++)
        {
            answer.Add(answerMoves[index]);
        }

        Score = score;
        IsAnswered = true;
    }

    private void SetScore(int score, ulong key)
    {
        answer.Clear();
        Score = score;
        Key = key;
        IsAnswered = false;
    }
}
