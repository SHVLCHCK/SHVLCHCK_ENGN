// 261227_code
// 261227_documentation
namespace Shvlchck.TurnPlanning;

/// <summary>
/// A game for two sides who take turns, as <see cref="TurnPlanner{TSituation, TMove}"/> needs to know it. The planner knows nothing
/// else about the game, so a card game or a board game can use it too.
/// </summary>
/// <remarks>
/// Every answer must depend only on what is given, and never on the time or on chance. Otherwise the same turn is planned differently
/// from one run to the next.
/// </remarks>
/// <typeparam name="TSituation">One situation of the game. The planner makes many and uses them again.</typeparam>
/// <typeparam name="TMove">One part of a turn. A turn can have any number of them.</typeparam>
public interface ITurnGame<TSituation, TMove>
    where TSituation : class
{
    /// <summary>Makes room for a situation. What is in it does not matter, because <see cref="Copy"/> comes next.</summary>
    /// <returns>A new situation.</returns>
    TSituation CreateSituation();

    /// <summary>
    /// Makes one situation the same as another one. Copy lists and arrays value by value, or else both would change together.
    /// </summary>
    /// <param name="from">The one that stays as it is.</param>
    /// <param name="to">The one that changes.</param>
    void Copy(TSituation from, TSituation to);

    /// <summary>Gets the number of the turn, which is another one as soon as the turn has passed to somebody else.</summary>
    /// <param name="situation">The situation.</param>
    /// <returns>The number, such as how many turns there were before.</returns>
    int GetTurn(TSituation situation);

    /// <summary>Says whose turn it is.</summary>
    /// <param name="situation">The situation.</param>
    /// <returns>A number for the side, such as 0 or 1.</returns>
    int GetSide(TSituation situation);

    /// <summary>Lists everything with which the turn can go on, always in the same order.</summary>
    /// <param name="situation">The situation.</param>
    /// <param name="isAnswer">True when the planner imagines what the other side does. A game can leave out rare moves then.</param>
    /// <param name="moves">The list to add to. It is empty at first. When it stays empty, the turn or the game is over.</param>
    void ListMoves(TSituation situation, bool isAnswer, List<TMove> moves);

    /// <summary>Does a move from the list, and ends the turn when the rules say so.</summary>
    /// <param name="situation">The situation to change.</param>
    /// <param name="move">The move.</param>
    /// <returns>False when it turns out to be impossible. Then the situation is of no use any more.</returns>
    bool TryMove(TSituation situation, TMove move);

    /// <summary>Says how good a situation is for a side. Higher is better.</summary>
    /// <param name="situation">The situation.</param>
    /// <param name="side">The number of the side.</param>
    /// <returns>The score. Only the difference between two scores counts.</returns>
    int Judge(TSituation situation, int side);

    /// <summary>
    /// Gets a number that is the same for two situations when they are the same, and otherwise almost always another one. It must not
    /// change from one run to the next, so do not use <see cref="object.GetHashCode"/> of texts.
    /// </summary>
    /// <param name="situation">The situation.</param>
    /// <returns>The number.</returns>
    ulong GetKey(TSituation situation);
}
