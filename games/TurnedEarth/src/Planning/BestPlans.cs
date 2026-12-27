// 261227_code
// 261227_documentation
namespace Shvlchck.Games.TurnedEarth.Planning;

/// <summary>
/// The best few plans, the best one first. Of two that lead to the same situation it keeps one, and of two that are equally good the
/// one that came first stays in front, so every run gives the same list.
/// </summary>
internal sealed class BestPlans<TSituation, TMove>
    where TSituation : class
{
    private readonly List<TurnPlan<TSituation, TMove>> plans = [];

    /// <summary>Plans that nobody needs now. They are used again, so that thinking makes no garbage.</summary>
    private readonly Stack<TurnPlan<TSituation, TMove>> spare = new();

    public IReadOnlyList<TurnPlan<TSituation, TMove>> Plans => plans;

    /// <summary>How many plans it keeps.</summary>
    public int Capacity { get; set; }

    public void Clear()
    {
        foreach (TurnPlan<TSituation, TMove> plan in plans)
        {
            spare.Push(plan);
        }

        plans.Clear();
    }

    /// <summary>Says whether a plan with this score would be kept.</summary>
    public bool IsGoodEnough(int score)
    {
        return plans.Count < Capacity || (Capacity > 0 && score > plans[^1].Score);
    }

    /// <summary>Says whether a plan leads to the same situation.</summary>
    public bool Contains(ulong key)
    {
        foreach (TurnPlan<TSituation, TMove> plan in plans)
        {
            if (plan.Key == key)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Makes room for a plan with a score, which must be good enough, and puts it in its place in the list.</summary>
    /// <param name="score">The score that the plan will have.</param>
    /// <param name="createSituation">Makes room for a situation, when there is no plan that can be used again.</param>
    /// <returns>The plan. What is in it is old, so fill it at once.</returns>
    public TurnPlan<TSituation, TMove> Insert(int score, Func<TSituation> createSituation)
    {
        TurnPlan<TSituation, TMove> plan;

        if (plans.Count == Capacity)
        {
            plan = plans[^1];
            plans.RemoveAt(plans.Count - 1);
        }
        else if (!spare.TryPop(out plan!))
        {
            plan = new TurnPlan<TSituation, TMove>(createSituation());
        }

        int place = plans.Count;

        while (place > 0 && plans[place - 1].Score < score)
        {
            place--;
        }

        plans.Insert(place, plan);
        return plan;
    }

    /// <summary>Puts the plans in order again after their scores have changed. Answered ones come first.</summary>
    public void Sort()
    {
        // The sort of .NET can swap two equal plans, and this one cannot.
        for (int index = 1; index < plans.Count; index++)
        {
            TurnPlan<TSituation, TMove> plan = plans[index];
            int place = index;

            while (place > 0 && IsBefore(plan, plans[place - 1]))
            {
                plans[place] = plans[place - 1];
                place--;
            }

            plans[place] = plan;
        }
    }

    private static bool IsBefore(TurnPlan<TSituation, TMove> plan, TurnPlan<TSituation, TMove> other)
    {
        return plan.IsAnswered == other.IsAnswered ? plan.Score > other.Score : plan.IsAnswered;
    }
}
