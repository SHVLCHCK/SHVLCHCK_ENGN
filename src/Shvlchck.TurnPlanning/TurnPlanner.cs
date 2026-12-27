// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.TurnPlanning;

/// <summary>
/// A computer player for any game with turns. It puts whole turns together, imagines the best answer of the other side to the best of
/// them, and chooses the one that is still good afterwards.
/// </summary>
/// <remarks>
/// It thinks in small parts, so that a game can go on drawing. How much it thinks is a number of situations and never a time, so the
/// same situation, settings and random numbers give the same plan on every computer.
/// <para>
/// It knows only what is in the situation that it gets. A game in which something is hidden has to give it a situation that holds
/// only what the side can know.
/// </para>
/// <para>
/// It looks one answer ahead and no further, so it is a good opponent in games with many moves in a turn, and a weak one in games such
/// as chess.
/// </para>
/// </remarks>
/// <typeparam name="TSituation">One situation of the game.</typeparam>
/// <typeparam name="TMove">One part of a turn.</typeparam>
public sealed class TurnPlanner<TSituation, TMove>
    where TSituation : class
{
    /// <summary>
    /// The share of the limit, in percent, after which it only finishes its own turn. The rest is for the answers. Only a turn with
    /// more moves than expected gets there, and then a shorter look at everything is better than no answer at all.
    /// </summary>
    private const int PercentForOwnTurn = 60;

    private readonly ITurnGame<TSituation, TMove> game;
    private readonly TurnSearch<TSituation, TMove> ownTurn;
    private readonly TurnSearch<TSituation, TMove> answer;
    private TurnPlannerSettings settings = new() { PlansKept = 1, PlansAnswered = 0, AnswersKept = 1, MostSituations = 1, AlmostEqual = 0 };
    private RandomNumbers random = new(0);
    private int side;

    /// <summary>The plan whose answer it looks for, or -1 while it still puts its own turn together.</summary>
    private int answeredPlan;
    private int situationsBeforeAnswer;

    /// <summary>Creates a planner. It can plan one turn after the other, so keep it.</summary>
    /// <param name="game">The rules of the game, and what is good in it.</param>
    public TurnPlanner(ITurnGame<TSituation, TMove> game)
    {
        ArgumentNullException.ThrowIfNull(game);
        this.game = game;
        ownTurn = new TurnSearch<TSituation, TMove>(game, isAnswer: false);
        answer = new TurnSearch<TSituation, TMove>(game, isAnswer: true);
    }

    /// <summary>Gets whether it has finished thinking. Then <see cref="ChosenPlan"/> is what it wants to do.</summary>
    public bool IsDone { get; private set; } = true;

    /// <summary>Gets how many situations it has looked at since it began.</summary>
    public int SituationCount { get; private set; }

    /// <summary>
    /// Gets the best plans, the best one first. Those with an answer come before the others. They count once it is done.
    /// </summary>
    public IReadOnlyList<TurnPlan<TSituation, TMove>> Plans => ownTurn.Found.Plans;

    /// <summary>Gets the number of the chosen plan in <see cref="Plans"/>. It counts once it is done.</summary>
    public int ChosenIndex { get; private set; }

    /// <summary>Gets the plan that it wants to do.</summary>
    /// <exception cref="InvalidOperationException">Thrown when it is not done, or has not begun yet.</exception>
    public TurnPlan<TSituation, TMove> ChosenPlan => IsDone && Plans.Count > 0
        ? Plans[ChosenIndex]
        : throw new InvalidOperationException("There is no plan yet. Call Begin, and then Step until IsDone is true.");

    /// <summary>Begins to think about a turn, and forgets the plans from before.</summary>
    /// <param name="start">The situation. It is copied, so it can change afterwards.</param>
    /// <param name="settings">How much to compare.</param>
    /// <param name="random">Chooses between plans that are almost equally good.</param>
    /// <exception cref="ArgumentException">Thrown when a setting makes no sense. The message says what to do.</exception>
    public void Begin(TSituation start, TurnPlannerSettings settings, RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        settings.ThrowIfWrong();
        this.settings = settings;
        this.random = random;
        side = game.GetSide(start);
        ownTurn.Begin(start, settings.PlansKept);
        SituationCount = 0;
        ChosenIndex = 0;
        answeredPlan = -1;
        IsDone = false;
    }

    /// <summary>Goes on thinking. Call it once in every step of the game until <see cref="IsDone"/> is true.</summary>
    /// <param name="mostSituations">
    /// How many situations it may look at now. Take a number that leaves enough time for the picture, or <see cref="int.MaxValue"/>
    /// to finish at once.
    /// </param>
    /// <returns>How many it has looked at. It is less only when it is done.</returns>
    public int Step(int mostSituations)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(mostSituations);
        int count = 0;

        while (!IsDone && count < mostSituations)
        {
            int most = Math.Min(mostSituations - count, settings.MostSituations - SituationCount);
            int looked = answeredPlan < 0 ? StepOwnTurn(most) : StepAnswer(most);
            count += looked;
            SituationCount += looked;

            if (!IsDone && SituationCount >= settings.MostSituations)
            {
                Finish();
            }
        }

        return count;
    }

    private int StepOwnTurn(int mostSituations)
    {
        int limit = settings.PlansAnswered > 0 ? (int)((long)settings.MostSituations * PercentForOwnTurn / 100) : settings.MostSituations;
        int most = mostSituations;

        if (SituationCount >= limit)
        {
            ownTurn.Hurry();
        }
        else
        {
            most = Math.Min(most, limit - SituationCount);
        }

        int looked = ownTurn.Step(most);

        if (ownTurn.IsDone)
        {
            BeginNextAnswer(SituationCount + looked);
        }

        return looked;
    }

    private int StepAnswer(int mostSituations)
    {
        // Each plan gets an equal share of what is left. Whoever needs much more than that looks at fewer answers.
        int plansLeft = Math.Min(settings.PlansAnswered, Plans.Count) - answeredPlan;
        int share = (settings.MostSituations - situationsBeforeAnswer) / plansLeft / 2;
        int most = mostSituations;

        if (SituationCount - situationsBeforeAnswer >= share)
        {
            answer.Hurry();
        }
        else
        {
            most = Math.Min(most, share - (SituationCount - situationsBeforeAnswer));
        }

        int looked = answer.Step(most);

        if (answer.IsDone)
        {
            TurnPlan<TSituation, TMove> best = answer.Found.Plans[0];
            TurnPlan<TSituation, TMove> plan = Plans[answeredPlan];
            game.Copy(best.Situation, plan.Situation);
            plan.SetAnswer(best.Moves, game.Judge(plan.Situation, side));
            BeginNextAnswer(SituationCount + looked);
        }

        return looked;
    }

    private void BeginNextAnswer(int situations)
    {
        answeredPlan++;

        if (answeredPlan >= Math.Min(settings.PlansAnswered, Plans.Count))
        {
            Finish();
            return;
        }

        TSituation situation = Plans[answeredPlan].Situation;
        situationsBeforeAnswer = situations;

        if (game.GetSide(situation) == side)
        {
            // The other side can do nothing, so its turn is over already.
            Plans[answeredPlan].SetAnswer([], Plans[answeredPlan].Score);
            BeginNextAnswer(situations);
            return;
        }

        answer.Begin(situation, settings.AnswersKept);
    }

    private void Finish()
    {
        ownTurn.Stop();
        ownTurn.Found.Sort();
        ChosenIndex = Choose();
        IsDone = true;
    }

    private int Choose()
    {
        int count = 1;

        while (count < Plans.Count
            && Plans[count].IsAnswered == Plans[0].IsAnswered
            && Plans[count].Score >= Plans[0].Score - settings.AlmostEqual)
        {
            count++;
        }

        return count > 1 ? random.NextInteger(0, count - 1) : 0;
    }
}
