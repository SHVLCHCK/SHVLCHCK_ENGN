// 261227_code
// 261227_documentation
namespace Shvlchck.TurnPlanning;

/// <summary>
/// Puts whole turns of one side together, move by move. After each move it keeps only the best few beginnings, so it does not have
/// to look at every turn that is possible.
/// </summary>
internal sealed class TurnSearch<TSituation, TMove>
    where TSituation : class
{
    private readonly ITurnGame<TSituation, TMove> game;
    private readonly bool isAnswer;
    private readonly Func<TSituation> createSituation;
    private readonly List<TMove> moves = [];
    private readonly BestPlans<TSituation, TMove> found = new();
    private BestPlans<TSituation, TMove> beginnings = new();
    private BestPlans<TSituation, TMove> longer = new();

    /// <summary>The situation in which the next move is tried.</summary>
    private TSituation trial;
    private int turn;
    private int side;
    private int plansKept;
    private int beginningIndex;
    private int moveIndex;

    /// <param name="game">The game.</param>
    /// <param name="isAnswer">True when it imagines the answer of the other side.</param>
    public TurnSearch(ITurnGame<TSituation, TMove> game, bool isAnswer)
    {
        this.game = game;
        this.isAnswer = isAnswer;
        createSituation = game.CreateSituation;
        trial = game.CreateSituation();
    }

    /// <summary>The whole turns that it has found, the best one first.</summary>
    public BestPlans<TSituation, TMove> Found => found;

    public bool IsDone { get; private set; } = true;

    /// <summary>Begins to look for turns.</summary>
    /// <param name="start">Where the turn begins. It is copied.</param>
    /// <param name="mostPlans">How many beginnings and whole turns to keep.</param>
    public void Begin(TSituation start, int mostPlans)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(mostPlans);
        plansKept = mostPlans;
        found.Clear();
        beginnings.Clear();
        longer.Clear();
        found.Capacity = plansKept;
        beginnings.Capacity = plansKept;
        longer.Capacity = plansKept;
        turn = game.GetTurn(start);
        side = game.GetSide(start);
        TurnPlan<TSituation, TMove> first = beginnings.Insert(score: 0, createSituation);
        game.Copy(start, first.OwnSituation);
        first.Begin(game.Judge(start, side), game.GetKey(start));
        beginningIndex = -1;
        moveIndex = 0;
        moves.Clear();
        IsDone = false;
    }

    /// <summary>Goes on looking.</summary>
    /// <param name="mostSituations">How many situations it may look at now.</param>
    /// <returns>How many it has looked at. It is less only when it is done.</returns>
    public int Step(int mostSituations)
    {
        int count = 0;

        while (!IsDone && count < mostSituations)
        {
            if (moveIndex == moves.Count)
            {
                GoToNextBeginning();
                continue;
            }

            TryMove(beginnings.Plans[beginningIndex], moves[moveIndex]);
            moveIndex++;
            count++;
        }

        return count;
    }

    /// <summary>From now on it goes on only with the best beginning, so that it is done soon.</summary>
    public void Hurry()
    {
        plansKept = 1;
    }

    /// <summary>Stops at once. When no whole turn was found, the best beginning takes its place.</summary>
    public void Stop()
    {
        if (!IsDone && found.Plans.Count == 0)
        {
            KeepAsFound((longer.Plans.Count > 0 ? longer : beginnings).Plans[0]);
        }

        IsDone = true;
    }

    private void GoToNextBeginning()
    {
        beginningIndex++;
        moveIndex = 0;
        moves.Clear();

        if (beginningIndex < Math.Min(beginnings.Plans.Count, plansKept))
        {
            TurnPlan<TSituation, TMove> beginning = beginnings.Plans[beginningIndex];
            game.ListMoves(beginning.OwnSituation, isAnswer, moves);

            if (moves.Count == 0)
            {
                KeepAsFound(beginning);
            }

            return;
        }

        if (longer.Plans.Count == 0 && found.Plans.Count == 0)
        {
            // Nothing in the list could be done after all, so the turn ends here.
            KeepAsFound(beginnings.Plans[0]);
        }

        beginnings.Clear();
        (beginnings, longer) = (longer, beginnings);
        longer.Capacity = plansKept;
        beginningIndex = -1;
        IsDone = beginnings.Plans.Count == 0;
    }

    private void TryMove(TurnPlan<TSituation, TMove> beginning, TMove move)
    {
        game.Copy(beginning.OwnSituation, trial);

        if (!game.TryMove(trial, move))
        {
            return;
        }

        int score = game.Judge(trial, side);
        BestPlans<TSituation, TMove> list = game.GetTurn(trial) == turn ? longer : found;

        if (!list.IsGoodEnough(score))
        {
            return;
        }

        ulong key = game.GetKey(trial);

        if (list.Contains(key))
        {
            return;
        }

        TurnPlan<TSituation, TMove> plan = list.Insert(score, createSituation);
        trial = plan.SwapSituation(trial);
        plan.Extend(beginning, move, score, key);
    }

    private void KeepAsFound(TurnPlan<TSituation, TMove> plan)
    {
        if (found.IsGoodEnough(plan.Score) && !found.Contains(plan.Key))
        {
            TurnPlan<TSituation, TMove> whole = found.Insert(plan.Score, createSituation);
            game.Copy(plan.OwnSituation, whole.OwnSituation);
            whole.TakeOver(plan);
        }
    }
}
