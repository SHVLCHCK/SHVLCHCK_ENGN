// 261230_code
// 261230_documentation
using Shvlchck.SavedGames;

namespace Shvlchck.Finds;

/// <summary>A thing that is carried.</summary>
/// <param name="Name">Its name in <c>finds.json</c>.</param>
/// <param name="Thing">What the file says about it.</param>
/// <param name="Count">How many of it there are, at least 1.</param>
public sealed record CarriedThing(string Name, ThingEntry Thing, int Count);

/// <summary>A thing that was given or taken.</summary>
/// <param name="Name">Its name in <c>finds.json</c>.</param>
/// <param name="Thing">What the file says about it.</param>
/// <param name="Count">How many came, or how many went, as a number below zero.</param>
public sealed record ThingChange(string Name, ThingEntry Thing, int Count);

/// <summary>
/// What somebody carries: a list of names and how many, which is kept in the saved game. It is no inventory with places to put things in,
/// and it does not know what a thing does. That is a rule of the game.
/// </summary>
/// <remarks>
/// It lives in the <see cref="GameMemory"/> that is handed to it, as the numbers <c>carries-</c> and the name of the thing. The first time
/// that a thing comes, the fact <see cref="FindsRules.GetFoundFact"/> is set, so a conversation or a quest can ask for it. It stays set.
/// </remarks>
public sealed class CarriedThings
{
    private const string CountPrefix = "carries-";
    private const string GivenPrefix = "given-";
    private const string TakenPrefix = "taken-";

    private static readonly IReadOnlyList<ThingChange> NoChanges = [];

    private readonly GameMemory memory;
    private readonly (string Fact, string Thing, string Done, int Count)[] changes;

    /// <summary>Gets to what somebody carries in a memory. Nothing changes by this.</summary>
    /// <param name="rules">The things of the game.</param>
    /// <param name="memory">What the game remembers.</param>
    public CarriedThings(FindsRules rules, GameMemory memory)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(memory);
        Rules = rules;
        this.memory = memory;
        changes =
        [
            .. rules.Gifts.Select(gift => (gift.Key, gift.Value, GivenPrefix + gift.Key, 1)),
            .. rules.Takes.Select(take => (take.Key, take.Value, TakenPrefix + take.Key, -1)),
        ];
    }

    /// <summary>Gets the memory in which it is kept.</summary>
    public GameMemory Memory => memory;

    /// <summary>Gets the things of the game.</summary>
    public FindsRules Rules { get; }

    /// <summary>Gives how many of a thing are carried.</summary>
    /// <param name="thing">Its name in the file.</param>
    /// <returns>The number, which is 0 when none is carried.</returns>
    /// <exception cref="ArgumentException">Thrown when the file has no such thing. The message lists those that there are.</exception>
    public int Count(string thing)
    {
        _ = GetEntry(thing);
        return memory.GetNumber(CountPrefix + thing) ?? 0;
    }

    /// <summary>Says whether a thing is carried.</summary>
    /// <param name="thing">Its name in the file.</param>
    /// <returns>Whether at least one is.</returns>
    /// <exception cref="ArgumentException">Thrown when the file has no such thing.</exception>
    public bool Has(string thing)
    {
        return Count(thing) > 0;
    }

    /// <summary>Puts a thing with what is carried. Of a thing that cannot be several, a second one is lost.</summary>
    /// <param name="thing">Its name in the file.</param>
    /// <param name="count">How many, at least 1.</param>
    /// <returns>How many came.</returns>
    /// <exception cref="ArgumentException">Thrown when the file has no such thing.</exception>
    public int Give(string thing, int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ThingEntry entry = GetEntry(thing);
        int before = Count(thing);
        int after = entry.CanBeSeveral == true ? before + count : 1;

        if (after == before)
        {
            return 0;
        }

        memory.SetNumber(CountPrefix + thing, after);
        memory.AddFact(FindsRules.GetFoundFact(thing));
        return after - before;
    }

    /// <summary>Takes a thing away, such as a key that is used up.</summary>
    /// <param name="thing">Its name in the file.</param>
    /// <param name="count">How many, at least 1.</param>
    /// <returns>Whether that many were there. When not, nothing changes.</returns>
    /// <exception cref="ArgumentException">Thrown when the file has no such thing.</exception>
    public bool Take(string thing, int count = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        int before = Count(thing);

        if (before < count)
        {
            return false;
        }

        memory.SetNumber(CountPrefix + thing, before - count);
        return true;
    }

    /// <summary>Gives everything that is carried, in the order of the file.</summary>
    /// <returns>The things.</returns>
    public IReadOnlyList<CarriedThing> List()
    {
        return
        [
            .. Rules.Things.Where(thing => Has(thing.Key)).Select(thing => new CarriedThing(thing.Key, thing.Value, Count(thing.Key))),
        ];
    }

    /// <summary>
    /// Gives and takes what <c>gifts</c> and <c>takes</c> of the file say, for the facts that were set since the last time. Each one happens
    /// once, also after loading a saved game. Call it after a conversation and after a chest was opened, or in every step: it makes no
    /// garbage when nothing changes.
    /// </summary>
    /// <returns>What came and went. A take when nothing of the thing is carried is not in the list, and does not happen later.</returns>
    public IReadOnlyList<ThingChange> FollowFacts()
    {
        List<ThingChange>? done = null;

        foreach ((string fact, string thing, string once, int count) in changes)
        {
            if (!memory.HasFact(fact) || memory.HasFact(once))
            {
                continue;
            }

            memory.AddFact(once);
            int changed = count > 0 ? Give(thing) : Take(thing) ? -1 : 0;

            if (changed != 0)
            {
                (done ??= []).Add(new ThingChange(thing, Rules.Things[thing], changed));
            }
        }

        return done ?? NoChanges;
    }

    private ThingEntry GetEntry(string thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return Rules.Things.TryGetValue(thing, out ThingEntry? entry) ? entry : throw new ArgumentException(
            $"There is no thing '{thing}' in {Rules.FileName}. The things are {string.Join(", ", Rules.Things.Keys)}.", nameof(thing));
    }
}
