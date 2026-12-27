// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.TurnedEarth.Planning;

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
/// </remarks>
internal sealed class TurnPlanner<TSituation, TMove>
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
    private PlannerSettings settings = new(1, 0, 0, 1, 0);
    private RandomNumbers random = new(0);
    private int side;

    /// <summary>The plan whose answer it looks for, or -1 while it still puts its own turn together.</summary>
    private int answeredPlan;
    private int situationsBeforeAnswer;

    public TurnPlanner(ITurnGame<TSituation, TMove> game)
    {
        this.game = game;
        ownTurn = new TurnSearch<TSituation, TMove>(game, isAnswer: false);
        answer = new TurnSearch<TSituation, TMove>(game, isAnswer: true);
    }

    public bool IsDone { get; private set; } = true;

    /// <summary>How many situations it has looked at since it began.</summary>
    public int Situations { get; private set; }

    /// <summary>The best plans, the best one first. Those with an answer come before the others.</summary>
    public IReadOnlyList<TurnPlan<TSituation, TMove>> Plans => ownTurn.Found.Plans;

    /// <summary>The number of the chosen plan in <see cref="Plans"/>. It counts once it is done.</summary>
    public int Chosen { get; private set; }

    /// <summary>Begins to think about a turn.</summary>
    /// <param name="start">The situation. It is copied, so it can change afterwards.</param>
    /// <param name="newSettings">How much to compare.</param>
    /// <param name="newRandom">Chooses between plans that are almost equally good.</param>
    public void Begin(TSituation start, PlannerSettings newSettings, RandomNumbers newRandom)
    {
        settings = newSettings;
        random = newRandom;
        side = game.GetSide(start);
        ownTurn.Begin(start, settings.PlansKept);
        Situations = 0;
        Chosen = 0;
        answeredPlan = -1;
        IsDone = false;
    }

    /// <summary>Goes on thinking.</summary>
    /// <param name="mostSituations">How many situations it may look at now.</param>
    /// <returns>How many it has looked at. It is less only when it is done.</returns>
    public int Step(int mostSituations)
    {
        int count = 0;

        while (!IsDone && count < mostSituations)
        {
            int most = Math.Min(mostSituations - count, settings.MostSituations - Situations);
            int looked = answeredPlan < 0 ? StepOwnTurn(most) : StepAnswer(most);
            count += looked;
            Situations += looked;

            if (!IsDone && Situations >= settings.MostSituations)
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

        if (Situations >= limit)
        {
            ownTurn.Hurry();
        }
        else
        {
            most = Math.Min(most, limit - Situations);
        }

        int looked = ownTurn.Step(most);

        if (ownTurn.IsDone)
        {
            BeginNextAnswer(Situations + looked);
        }

        return looked;
    }

    private int StepAnswer(int mostSituations)
    {
        // Each plan gets an equal share of what is left. Whoever needs much more than that looks at fewer answers.
        int plansLeft = Math.Min(settings.PlansAnswered, Plans.Count) - answeredPlan;
        int share = (settings.MostSituations - situationsBeforeAnswer) / plansLeft / 2;
        int most = mostSituations;

        if (Situations - situationsBeforeAnswer >= share)
        {
            answer.Hurry();
        }
        else
        {
            most = Math.Min(most, share - (Situations - situationsBeforeAnswer));
        }

        int looked = answer.Step(most);

        if (answer.IsDone)
        {
            TurnPlan<TSituation, TMove> best = answer.Found.Plans[0];
            TurnPlan<TSituation, TMove> plan = Plans[answeredPlan];
            game.Copy(best.Situation, plan.Situation);
            plan.SetAnswer(best.Moves, game.Judge(plan.Situation, side));
            BeginNextAnswer(Situations + looked);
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

        answer.Begin(situation, Math.Max(settings.AnswersKept, 1));
    }

    private void Finish()
    {
        ownTurn.Stop();
        ownTurn.Found.Sort();
        Chosen = Choose();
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
