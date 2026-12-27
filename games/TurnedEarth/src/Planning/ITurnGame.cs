// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Planning;

/// <summary>
/// A game for two sides who take turns, as <see cref="TurnPlanner{TSituation, TMove}"/> needs to know it. The planner knows nothing
/// else about the game, so a card game or a board game can use it too.
/// </summary>
/// <typeparam name="TSituation">One situation of the game. The planner makes many and uses them again.</typeparam>
/// <typeparam name="TMove">One part of a turn. A turn can have any number of them.</typeparam>
internal interface ITurnGame<TSituation, TMove>
    where TSituation : class
{
    /// <summary>Makes room for a situation. What is in it does not matter, because <see cref="Copy"/> comes next.</summary>
    TSituation CreateSituation();

    /// <summary>Makes one situation the same as another one.</summary>
    void Copy(TSituation from, TSituation to);

    /// <summary>Gives a number for the turn, which is another one as soon as the turn has passed.</summary>
    int GetTurn(TSituation situation);

    /// <summary>Says whose turn it is.</summary>
    int GetSide(TSituation situation);

    /// <summary>Lists everything with which the turn can go on, always in the same order.</summary>
    /// <param name="situation">The situation.</param>
    /// <param name="isAnswer">True when the planner imagines what the other side does. A game can leave out rare moves then.</param>
    /// <param name="moves">The list to add to. It is empty. When it stays empty, the turn or the game is over.</param>
    void ListMoves(TSituation situation, bool isAnswer, List<TMove> moves);

    /// <summary>Does a move from the list.</summary>
    /// <returns>False when it turns out to be impossible. Then the situation is of no use any more.</returns>
    bool TryMove(TSituation situation, TMove move);

    /// <summary>Says how good a situation is for a side. Higher is better.</summary>
    int Judge(TSituation situation, int side);

    /// <summary>
    /// Gives a number that is the same for two situations when they are the same. It must not change from one run to the next.
    /// </summary>
    ulong GetKey(TSituation situation);
}
