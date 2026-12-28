// 261228_code
// 261228_documentation
namespace Shvlchck.Effects;

/// <summary>Keeps everything that flies, in a fixed number of places.</summary>
/// <remarks>
/// When all places are taken, something new gets the place of something that is less important, or of something as important whose time is mostly
/// over. So hits can still be seen when very many effects run at once.
/// </remarks>
internal sealed class ThingStore
{
    /// <summary>Something as important gives up its place only after this part of its time.</summary>
    private const float LeastShareOfEqual = 0.5f;

    private static readonly int Levels = Enum.GetValues<PartImportance>().Length;

    private readonly EffectThing[] things;
    private readonly RibbonTrails trails;
    private readonly int[] countsBySlot;
    private readonly int[] countsByImportance = new int[Levels];

    /// <summary>Up to where somebody looked in this step for something of an importance that can go.</summary>
    private readonly int[] searched = new int[Levels];

    /// <summary>The same, for things as important as the new one.</summary>
    private readonly int[] searchedForEqual = new int[Levels];

    public ThingStore(int mostThings, int mostEffects, RibbonTrails trails)
    {
        things = new EffectThing[mostThings];
        countsBySlot = new int[mostEffects];
        this.trails = trails;
    }

    public int Count { get; private set; }

    /// <summary>All things. Until places had to be given away, the oldest are first.</summary>
    public Span<EffectThing> Things => things.AsSpan(0, Count);

    /// <summary>Whether something of an effect is left.</summary>
    public bool HasSomethingOf(int slot)
    {
        return countsBySlot[slot] > 0;
    }

    /// <summary>Takes something new, and may give it the place of something less important.</summary>
    /// <returns>Whether there was a place for it.</returns>
    public bool TryAdd(in EffectThing thing)
    {
        if (Count < things.Length)
        {
            things[Count] = thing;
            Count++;
        }
        else if (FindPlaceToGiveAway(thing.Part.Importance) is int place and >= 0)
        {
            Forget(things[place]);
            things[place] = thing;
        }
        else
        {
            return false;
        }

        countsBySlot[thing.Slot]++;
        countsByImportance[(int)thing.Part.Importance]++;
        return true;
    }

    /// <summary>Removes everything that does not pass a test, and keeps the order of the rest.</summary>
    /// <param name="keep">The test, which can also change the thing.</param>
    /// <param name="state">What the test needs.</param>
    public void KeepOnly<TState>(ThingTest<TState> keep, TState state)
    {
        int kept = 0;

        for (int index = 0; index < Count; index++)
        {
            if (!keep(ref things[index], state))
            {
                Forget(things[index]);
                continue;
            }

            if (kept != index)
            {
                things[kept] = things[index];
            }

            kept++;
        }

        Count = kept;
        Array.Clear(searched);
        Array.Clear(searchedForEqual);
    }

    public void Clear()
    {
        Count = 0;
        Array.Clear(countsBySlot);
        Array.Clear(countsByImportance);
    }

    private void Forget(in EffectThing thing)
    {
        countsBySlot[thing.Slot]--;
        countsByImportance[(int)thing.Part.Importance]--;
        trails.Release(thing.Trail);
    }

    private int FindPlaceToGiveAway(PartImportance importance)
    {
        for (PartImportance less = PartImportance.Low; less < importance; less++)
        {
            if (countsByImportance[(int)less] > 0 && Find(less, leastShare: 0f, searched) is int place and >= 0)
            {
                return place;
            }
        }

        return Find(importance, LeastShareOfEqual, searchedForEqual);
    }

    /// <summary>Goes on where the last search ended, so that all searches of a step together look at each thing once.</summary>
    private int Find(PartImportance importance, float leastShare, int[] searchedUntil)
    {
        ref int place = ref searchedUntil[(int)importance];

        for (; place < Count; place++)
        {
            if (things[place].Part.Importance == importance && things[place].Particle.Share >= leastShare)
            {
                place++;
                return place - 1;
            }
        }

        return -1;
    }
}

/// <summary>Decides whether a thing stays.</summary>
internal delegate bool ThingTest<TState>(ref EffectThing thing, TState state);
