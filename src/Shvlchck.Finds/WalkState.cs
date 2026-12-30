// 261230_code
// 261230_documentation
namespace Shvlchck.Finds;

/// <summary>How far a walk through a game has come: the facts, what is carried, and what was done.</summary>
internal sealed class WalkState
{
    private readonly FindsRules rules;

    /// <summary>Whether keys are never used up and nothing is taken, which gives everything that a player could ever get to.</summary>
    private readonly bool keepsAll;

    public WalkState(FindsRules rules, int deeds, bool keepsAll)
    {
        this.rules = rules;
        this.keepsAll = keepsAll;
        Done = new bool[deeds];
    }

    private WalkState(WalkState other)
    {
        rules = other.rules;
        keepsAll = other.keepsAll;
        Done = (bool[])other.Done.Clone();
        Facts = [.. other.Facts];
        Counts = new Dictionary<string, int>(other.Counts);
    }

    public bool[] Done { get; }

    public HashSet<string> Facts { get; } = [];

    public Dictionary<string, int> Counts { get; } = [];

    public WalkState Copy()
    {
        return new WalkState(this);
    }

    public int Count(string thing)
    {
        return Counts.GetValueOrDefault(thing);
    }

    public bool CanDo(Deed deed, bool[][,] reached)
    {
        return deed.NeedsFacts.All(Facts.Contains)
            && (deed.NeedsThing is null || Count(deed.NeedsThing) > 0)
            && (deed.Tiles is null || WalkGround.IsNear(reached[deed.Area], deed.Tiles));
    }

    public void Do(int index, Deed deed)
    {
        Done[index] = true;

        if (deed.UsesItUp && !keepsAll && deed.NeedsThing is string used)
        {
            Counts[used] = Count(used) - 1;
        }

        foreach ((string thing, int count) in deed.Holds)
        {
            Give(thing, count);
        }

        foreach (string fact in deed.SetsFacts)
        {
            AddFact(fact);
        }
    }

    public void AddFact(string fact)
    {
        if (!Facts.Add(fact))
        {
            return;
        }

        if (rules.Gifts.TryGetValue(fact, out string? given))
        {
            Give(given, 1);
        }

        if (!keepsAll && rules.Takes.TryGetValue(fact, out string? taken) && Count(taken) > 0)
        {
            Counts[taken] = Count(taken) - 1;
        }
    }

    private void Give(string thing, int count)
    {
        Counts[thing] = rules.Things[thing].CanBeSeveral == true ? Count(thing) + count : 1;
        AddFact(FindsRules.GetFoundFact(thing));
    }
}
