// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>Remembers where things were a moment ago, for the bands behind them. It has a fixed number of places.</summary>
internal sealed class RibbonTrails
{
    /// <summary>More bands at once would not be told apart, and each needs a little memory.</summary>
    private const int MostTrails = 256;

    private readonly RibbonTrail[] trails;
    private int loosest;

    public RibbonTrails(int mostThings, int mostEffects)
    {
        trails = [.. Enumerable.Range(0, Math.Min(mostThings + mostEffects, MostTrails)).Select(_ => new RibbonTrail())];
    }

    public ReadOnlySpan<RibbonTrail> Trails => trails;

    /// <summary>Begins a band. When all places are taken, a band whose thing is gone gives up its own.</summary>
    /// <returns>Its place, or -1 when there is none.</returns>
    public int Begin(int slot, ReadyRibbon ribbon, float width, float opacity, Vector3 place, float moment)
    {
        int found = FindFree();

        if (found >= 0)
        {
            trails[found].Begin(slot, ribbon, width, opacity, place, moment);
        }

        return found;
    }

    /// <summary>Lets the front of a band follow its thing.</summary>
    public void Follow(int trail, Vector3 place, float moment)
    {
        if (trail >= 0)
        {
            trails[trail].Follow(place, moment);
        }
    }

    /// <summary>Lets a band end where it is, because its thing is gone. The rest of it still fades.</summary>
    public void Release(int trail)
    {
        if (trail >= 0)
        {
            trails[trail].IsLoose = true;
        }
    }

    /// <summary>Lets the time of an effect go on for its bands whose things are gone.</summary>
    public void GoOn(int slot, float moment)
    {
        foreach (RibbonTrail trail in trails)
        {
            if (trail.Slot == slot && trail.IsLoose)
            {
                trail.GoOn(moment);
            }
        }
    }

    public bool HasSomethingOf(int slot)
    {
        foreach (RibbonTrail trail in trails)
        {
            if (trail.Slot == slot)
            {
                return true;
            }
        }

        return false;
    }

    public void RemoveSlot(int slot)
    {
        foreach (RibbonTrail trail in trails)
        {
            if (trail.Slot == slot)
            {
                trail.Free();
            }
        }
    }

    public void Clear()
    {
        foreach (RibbonTrail trail in trails)
        {
            trail.Free();
        }
    }

    private int FindFree()
    {
        for (int index = 0; index < trails.Length; index++)
        {
            if (trails[index].IsFree)
            {
                return index;
            }
        }

        for (int searched = 0; searched < trails.Length; searched++)
        {
            loosest = (loosest + 1) % trails.Length;

            if (trails[loosest].IsLoose)
            {
                return loosest;
            }
        }

        return -1;
    }
}

/// <summary>Where one thing was during the last moments.</summary>
internal sealed class RibbonTrail
{
    /// <summary>So many places are remembered, besides the one where the thing is now.</summary>
    public const int MostPlaces = 32;

    private const int NoSlot = -1;

    private readonly Vector3[] places = new Vector3[MostPlaces];
    private readonly float[] moments = new float[MostPlaces];
    private int newest;
    private float headMoment;

    /// <summary>The place of its effect in the player.</summary>
    public int Slot { get; private set; } = NoSlot;

    public bool IsFree => Slot == NoSlot;

    /// <summary>Whether its thing is gone.</summary>
    public bool IsLoose { get; set; }

    public ReadyRibbon Ribbon { get; private set; } = null!;

    public float Width { get; private set; }

    public float Opacity { get; private set; }

    /// <summary>Where the thing is now, and where it was a step ago.</summary>
    public Vector3 Head { get; private set; }

    public Vector3 PreviousHead { get; private set; }

    /// <summary>How old the front is, in seconds. It is 0 as long as the thing is there.</summary>
    public float HeadAge => Now - headMoment;

    /// <summary>How many places it remembers.</summary>
    public int Count { get; private set; }

    /// <summary>The moment for which it was last moved on, in the time of the effect.</summary>
    private float Now { get; set; }

    /// <summary>Gives a place that it remembers. 0 is the newest one.</summary>
    public (Vector3 Place, float Age) GetPlace(int index)
    {
        int stored = (newest - index + MostPlaces) % MostPlaces;
        return (places[stored], Now - moments[stored]);
    }

    public void Begin(int slot, ReadyRibbon ribbon, float width, float opacity, Vector3 place, float moment)
    {
        Slot = slot;
        Ribbon = ribbon;
        Width = width;
        Opacity = opacity;
        IsLoose = false;
        Head = place;
        PreviousHead = place;
        headMoment = moment;
        Now = moment;
        Count = 0;
        Remember(place, moment);
    }

    public void Follow(Vector3 place, float moment)
    {
        // A few places stay free, so that the oldest ones are gone before their memory is needed.
        float secondsBetweenPlaces = Ribbon.Life / (MostPlaces - 4);

        if (moment - moments[newest] >= secondsBetweenPlaces && headMoment > moments[newest])
        {
            Remember(Head, headMoment);
        }

        PreviousHead = Head;
        Head = place;
        headMoment = moment;
        Now = moment;
        ForgetOld();
    }

    public void GoOn(float moment)
    {
        PreviousHead = Head;
        Now = moment;
        ForgetOld();

        if (HeadAge >= Ribbon.Life)
        {
            Free();
        }
    }

    public void Free()
    {
        Slot = NoSlot;
        IsLoose = false;
    }

    private void Remember(Vector3 place, float moment)
    {
        newest = (newest + 1) % MostPlaces;
        places[newest] = place;
        moments[newest] = moment;
        Count = Math.Min(Count + 1, MostPlaces);
    }

    private void ForgetOld()
    {
        while (Count > 0 && GetPlace(Count - 1).Age > Ribbon.Life)
        {
            Count--;
        }
    }
}
