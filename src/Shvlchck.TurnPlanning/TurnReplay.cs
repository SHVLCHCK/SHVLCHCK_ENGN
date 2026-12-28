// 261227_code
// 261227_documentation
namespace Shvlchck.TurnPlanning;

/// <summary>Does the moves of a turn once more in another situation, to see where they lead when something hidden is different.</summary>
internal sealed class TurnReplay<TSituation, TMove>
    where TSituation : class
{
    private readonly ITurnGame<TSituation, TMove> game;
    private readonly List<TMove> moves = [];

    /// <summary>The situation in which the next move is tried.</summary>
    private TSituation trial;
    private int turn;
    private int nextMove;

    public TurnReplay(ITurnGame<TSituation, TMove> game)
    {
        this.game = game;
        trial = game.CreateSituation();
        Situation = game.CreateSituation();
    }

    /// <summary>The situation after the moves, once it is done.</summary>
    public TSituation Situation { get; private set; }

    public bool IsDone => nextMove == moves.Count;

    /// <summary>Begins with the first move.</summary>
    /// <param name="start">Where the turn begins. It is copied.</param>
    /// <param name="turnMoves">The moves. They are copied too.</param>
    public void Begin(TSituation start, IReadOnlyList<TMove> turnMoves)
    {
        Stop();

        for (int index = 0; index < turnMoves.Count; index++)
        {
            moves.Add(turnMoves[index]);
        }

        game.Copy(start, Situation);
        turn = game.GetTurn(start);
    }

    /// <summary>Goes on.</summary>
    /// <param name="mostSituations">How many moves it may do now.</param>
    /// <returns>How many it has tried. It is less only when it is done.</returns>
    public int Step(int mostSituations)
    {
        int count = 0;

        while (!IsDone && count < mostSituations)
        {
            game.Copy(Situation, trial);
            count++;

            if (!game.TryMove(trial, moves[nextMove]))
            {
                // With this guess, the rest of the turn cannot be done.
                nextMove = moves.Count;
                return count;
            }

            (Situation, trial) = (trial, Situation);
            nextMove = game.GetTurn(Situation) == turn ? nextMove + 1 : moves.Count;
        }

        return count;
    }

    /// <summary>Forgets the moves that are left.</summary>
    public void Stop()
    {
        moves.Clear();
        nextMove = 0;
    }
}
