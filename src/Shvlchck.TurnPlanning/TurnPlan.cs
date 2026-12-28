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
    private readonly List<TurnOutcome<TSituation, TMove>> outcomes = [];

    /// <param name="situation">Room for the situation after the moves.</param>
    internal TurnPlan(TSituation situation)
    {
        OwnSituation = situation;
    }

    /// <summary>Gets the moves of the turn, in their order.</summary>
    public IReadOnlyList<TMove> Moves => moves;

    /// <summary>
    /// Gets the best answer of the other side that was found. It is empty when none was looked for. With several guesses, it is the one
    /// for the first guess.
    /// </summary>
    public IReadOnlyList<TMove> Answer => IsAnswered ? outcomes[0].Answer : [];

    /// <summary>
    /// Gets the situation after the moves, and after the answer when there is one. With several guesses, it is the one for the first
    /// guess.
    /// </summary>
    public TSituation Situation => IsAnswered ? outcomes[0].Situation : OwnSituation;

    /// <summary>
    /// Gets what comes out for each guess of what is hidden, in the order of the guesses. Without guesses there is one, and when no
    /// answer was looked for there is none.
    /// </summary>
    public IReadOnlyList<TurnOutcome<TSituation, TMove>> Outcomes => outcomes;

    /// <summary>
    /// Gets how good this situation is for whoever makes the plan. With several guesses, it is the average of <see cref="Outcomes"/>.
    /// </summary>
    public int Score { get; private set; }

    /// <summary>Gets whether the answer of the other side is part of the score.</summary>
    public bool IsAnswered => outcomes.Count > 0;

    /// <summary>The situation after the moves alone, also when there is an answer.</summary>
    internal TSituation OwnSituation { get; private set; }

    /// <summary>The key of the situation after the moves.</summary>
    internal ulong Key { get; private set; }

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
        TSituation old = OwnSituation;
        OwnSituation = newSituation;
        return old;
    }

    /// <summary>Remembers what comes out for every guess. The score becomes the average.</summary>
    internal void SetOutcomes(List<TurnOutcome<TSituation, TMove>> newOutcomes)
    {
        long sum = 0;

        foreach (TurnOutcome<TSituation, TMove> outcome in newOutcomes)
        {
            outcomes.Add(outcome);
            sum += outcome.Score;
        }

        Score = (int)(sum / outcomes.Count);
    }

    /// <summary>Gives back what came out, so that it can be used again.</summary>
    internal void ReturnOutcomes(Stack<TurnOutcome<TSituation, TMove>> spare)
    {
        foreach (TurnOutcome<TSituation, TMove> outcome in outcomes)
        {
            spare.Push(outcome);
        }

        outcomes.Clear();
    }

    private void SetScore(int score, ulong key)
    {
        Score = score;
        Key = key;
    }
}
