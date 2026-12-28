// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>One beginning of a lamp, a bend or a shape, or of any part at a place where something burst.</summary>
internal struct EffectMoment
{
    /// <summary>The place of its effect in the player.</summary>
    public int Slot;

    /// <summary>The place of the part in its effect.</summary>
    public int Part;

    /// <summary>When it begins, in the time of the effect.</summary>
    public float Begin;

    public bool HasBegun;

    /// <summary>Where something burst, or null for the place of the effect.</summary>
    public Vector3? Place;

    /// <summary>What was chosen for the strength of a lamp or a bend, or for how solid a shape is.</summary>
    public float Number;

    /// <summary>What was chosen for the reach of a lamp, or for the size of a bend or a shape.</summary>
    public float OtherNumber;

    /// <summary>How far a shape is turned at first, and how far it turns each second, in radians.</summary>
    public float Turned;
    public float TurnSpeed;

    /// <summary>Whether it would be one flash too many, so that nothing of it is seen.</summary>
    public bool IsHeldBack;
}

/// <summary>Keeps what began where something burst, in a fixed number of places.</summary>
internal sealed class MomentStore(int mostMoments)
{
    private readonly EffectMoment[] moments = new EffectMoment[mostMoments];
    private readonly PartImportance[] importances = new PartImportance[mostMoments];
    private int count;

    public Span<EffectMoment> Moments => moments.AsSpan(0, count);

    /// <summary>Takes something new. When all places are taken, it gets that of something less important, or none.</summary>
    public void Add(in EffectMoment moment, PartImportance importance)
    {
        int place = count < moments.Length ? count++ : FindLessImportant(importance);

        if (place >= 0)
        {
            moments[place] = moment;
            importances[place] = importance;
        }
    }

    public void RemoveAt(int index)
    {
        count--;
        moments.AsSpan(index + 1, count - index).CopyTo(moments.AsSpan(index));
        importances.AsSpan(index + 1, count - index).CopyTo(importances.AsSpan(index));
    }

    public void RemoveSlot(int slot)
    {
        for (int index = count - 1; index >= 0; index--)
        {
            if (moments[index].Slot == slot)
            {
                RemoveAt(index);
            }
        }
    }

    public bool HasSomethingOf(int slot)
    {
        foreach (ref readonly EffectMoment moment in Moments)
        {
            if (moment.Slot == slot)
            {
                return true;
            }
        }

        return false;
    }

    public void Clear()
    {
        count = 0;
    }

    private int FindLessImportant(PartImportance importance)
    {
        int found = -1;

        for (int index = 0; index < count; index++)
        {
            if (importances[index] < importance && (found < 0 || importances[index] < importances[found]))
            {
                found = index;
            }
        }

        return found;
    }
}
