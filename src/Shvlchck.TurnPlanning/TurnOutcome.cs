// 261227_code
// 261227_documentation
namespace Shvlchck.TurnPlanning;

/// <summary>
/// What comes out when a <see cref="TurnPlan{TSituation, TMove}"/> is tried in one situation, and the other side gives its best answer.
/// With several guesses of what is hidden, a plan has one for each guess.
/// </summary>
/// <remarks>The planner uses it again for its next turn, like the plan.</remarks>
/// <typeparam name="TSituation">One situation of the game.</typeparam>
/// <typeparam name="TMove">One part of a turn.</typeparam>
public sealed class TurnOutcome<TSituation, TMove>
    where TSituation : class
{
    private readonly List<TMove> answer = [];

    /// <param name="situation">Room for the situation after the answer.</param>
    internal TurnOutcome(TSituation situation)
    {
        Situation = situation;
    }

    /// <summary>Gets the best answer of the other side that was found. It is empty when the other side could do nothing.</summary>
    public IReadOnlyList<TMove> Answer => answer;

    /// <summary>Gets the situation after the answer.</summary>
    public TSituation Situation { get; }

    /// <summary>Gets how good this situation is for whoever makes the plan.</summary>
    public int Score { get; private set; }

    /// <summary>Remembers another answer. The situation is set already.</summary>
    internal void Set(IReadOnlyList<TMove> answerMoves, int score)
    {
        answer.Clear();

        // A loop over the numbers makes no garbage, which adding an interface at once would.
        for (int index = 0; index < answerMoves.Count; index++)
        {
            answer.Add(answerMoves[index]);
        }

        Score = score;
    }
}
