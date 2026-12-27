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
/// only what the side can know. When it matters what is hidden, such as the cards of the other side, give several guesses to
/// <see cref="BeginWithGuesses"/>.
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
    private readonly TurnReplay<TSituation, TMove> replay;

    /// <summary>The guesses after the first one. There can be more than are used now, so that they can be used again.</summary>
    private readonly List<TSituation> otherGuesses = [];

    /// <summary>What came out for the plan that is answered now, one for each guess so far.</summary>
    private readonly List<TurnOutcome<TSituation, TMove>> outcomes = [];

    /// <summary>Outcomes that nobody needs now.</summary>
    private readonly Stack<TurnOutcome<TSituation, TMove>> spareOutcomes = new();
    private TurnPlannerSettings settings = new() { PlansKept = 1, PlansAnswered = 0, AnswersKept = 1, MostSituations = 1, AlmostEqual = 0 };
    private RandomNumbers random = new(0);
    private int side;
    private int guessCount;

    /// <summary>The plan whose answers it looks for, or -1 while it still puts its own turn together.</summary>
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
        replay = new TurnReplay<TSituation, TMove>(game);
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
        guessCount = 1;
        BeginOwnTurn(start, settings, random);
    }

    /// <summary>
    /// Begins to think about a turn in a game in which something is hidden, such as the cards of the other side. It tries each of its
    /// best turns in every guess, imagines the best answer there, and compares the averages.
    /// </summary>
    /// <remarks>
    /// Each guess is a situation that could be true: all that the side knows is the same in every one, and what it does not know is
    /// filled in by chance. Make them only from what the side knows, or else it cheats.
    /// <para>
    /// It puts its own turn together in the first guess, so a move there must not be one that only this guess allows. When something
    /// hidden comes to light in the middle of a turn, begin again with new guesses. Without answers, only the first guess counts.
    /// </para>
    /// <para>The limit of the settings is for all guesses together, so ten guesses need about ten times as many situations.</para>
    /// </remarks>
    /// <param name="guesses">The guesses, at least one. They are copied, so they can change afterwards.</param>
    /// <param name="settings">How much to compare.</param>
    /// <param name="random">Chooses between plans that are almost equally good.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when there is no guess, when it is not the same side's turn in all of them, or when a setting makes no sense. The message
    /// says what to do.
    /// </exception>
    public void BeginWithGuesses(IReadOnlyList<TSituation> guesses, TurnPlannerSettings settings, RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(guesses);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        settings.ThrowIfWrong();
        ThrowIfWrong(guesses);
        guessCount = guesses.Count;

        for (int index = 1; index < guesses.Count; index++)
        {
            if (otherGuesses.Count < index)
            {
                otherGuesses.Add(game.CreateSituation());
            }

            game.Copy(guesses[index], otherGuesses[index - 1]);
        }

        BeginOwnTurn(guesses[0], settings, random);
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
            int looked = answeredPlan < 0 ? StepOwnTurn(most) : replay.IsDone ? StepAnswer(most) : StepReplay(most);
            count += looked;
            SituationCount += looked;

            if (!IsDone && SituationCount >= settings.MostSituations)
            {
                Finish();
            }
        }

        return count;
    }

    private void ThrowIfWrong(IReadOnlyList<TSituation> guesses)
    {
        if (guesses.Count == 0)
        {
            throw new ArgumentException("There must be at least one guess of what is hidden.", nameof(guesses));
        }

        for (int index = 1; index < guesses.Count; index++)
        {
            if (game.GetSide(guesses[index]) != game.GetSide(guesses[0]))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"In guess {index} it is another side's turn than in guess 0. A side knows whose turn it is."),
                    nameof(guesses));
            }
        }
    }

    private void BeginOwnTurn(TSituation start, TurnPlannerSettings newSettings, RandomNumbers newRandom)
    {
        settings = newSettings;
        random = newRandom;
        side = game.GetSide(start);

        // Only plans in this list were ever answered.
        for (int index = 0; index < Plans.Count; index++)
        {
            Plans[index].ReturnOutcomes(spareOutcomes);
        }

        ReturnUnusedOutcomes();
        replay.Stop();
        ownTurn.Begin(start, settings.PlansKept);
        SituationCount = 0;
        ChosenIndex = 0;
        answeredPlan = -1;
        IsDone = false;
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
            answeredPlan = 0;
            BeginNextAnswer(SituationCount + looked);
        }

        return looked;
    }

    private int StepReplay(int mostSituations)
    {
        int looked = replay.Step(mostSituations);

        if (replay.IsDone && !TryBeginAnswer(replay.Situation))
        {
            BeginNextAnswer(SituationCount + looked);
        }

        return looked;
    }

    private int StepAnswer(int mostSituations)
    {
        // Each answer gets an equal share of what is left. Whoever needs much more than that looks at fewer answers.
        int answersLeft = ((CountAnsweredPlans() - answeredPlan) * guessCount) - outcomes.Count;
        int share = (settings.MostSituations - situationsBeforeAnswer) / answersLeft / 2;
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
            KeepOutcome(best.OwnSituation, best.Moves);
            BeginNextAnswer(SituationCount + looked);
        }

        return looked;
    }

    private int CountAnsweredPlans()
    {
        return Math.Min(settings.PlansAnswered, Plans.Count);
    }

    /// <summary>Goes on with the next guess for the same plan, or with the next plan, until there is something to look at.</summary>
    private void BeginNextAnswer(int situations)
    {
        while (answeredPlan < CountAnsweredPlans())
        {
            TurnPlan<TSituation, TMove> plan = Plans[answeredPlan];
            situationsBeforeAnswer = situations;

            if (outcomes.Count > 0)
            {
                replay.Begin(otherGuesses[outcomes.Count - 1], plan.Moves);

                if (!replay.IsDone)
                {
                    return;
                }
            }

            // The plan itself was made in the first guess, so its situation is there already.
            if (TryBeginAnswer(outcomes.Count == 0 ? plan.OwnSituation : replay.Situation))
            {
                return;
            }
        }

        Finish();
    }

    /// <summary>Begins to look for the answer in a situation after a plan.</summary>
    /// <returns>False when the other side can do nothing, because its turn is over already or did not come.</returns>
    private bool TryBeginAnswer(TSituation situation)
    {
        if (game.GetSide(situation) == side)
        {
            KeepOutcome(situation, []);
            return false;
        }

        answer.Begin(situation, settings.AnswersKept);
        return true;
    }

    /// <summary>Keeps what came out for a guess. After the last guess the plan is answered.</summary>
    private void KeepOutcome(TSituation situation, IReadOnlyList<TMove> answerMoves)
    {
        if (!spareOutcomes.TryPop(out TurnOutcome<TSituation, TMove>? outcome))
        {
            outcome = new TurnOutcome<TSituation, TMove>(game.CreateSituation());
        }

        game.Copy(situation, outcome.Situation);
        outcome.Set(answerMoves, game.Judge(outcome.Situation, side));
        outcomes.Add(outcome);

        if (outcomes.Count == guessCount)
        {
            Plans[answeredPlan].SetOutcomes(outcomes);
            outcomes.Clear();
            answeredPlan++;
        }
    }

    /// <summary>Gives back the outcomes of a plan that was not tried in every guess. An average of fewer would not be fair.</summary>
    private void ReturnUnusedOutcomes()
    {
        foreach (TurnOutcome<TSituation, TMove> outcome in outcomes)
        {
            spareOutcomes.Push(outcome);
        }

        outcomes.Clear();
    }

    private void Finish()
    {
        ReturnUnusedOutcomes();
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
