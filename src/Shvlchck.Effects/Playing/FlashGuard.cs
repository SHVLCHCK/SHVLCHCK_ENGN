// 261228_code
// 261228_documentation
namespace Shvlchck.Effects;

/// <summary>Never lets the view flash more than three times in one second, however many effects a game starts at once.</summary>
internal sealed class FlashGuard
{
    /// <summary>So many can be remembered. With three in each second, that is enough for ten seconds.</summary>
    private const int MostRemembered = 32;

    /// <summary>
    /// What this counts as one second. It is a little longer, because a flash that looks like one with another can be a little earlier or later.
    /// </summary>
    private const float OneSecond = 1f + (EffectTimes.SameMoment * 2f);

    /// <summary>How long ago each flash was, in seconds. Those that will come are below 0.</summary>
    private readonly float[] ages = [.. Enumerable.Repeat(float.PositiveInfinity, MostRemembered)];

    public void Step(float seconds)
    {
        for (int index = 0; index < ages.Length; index++)
        {
            ages[index] += seconds;
        }
    }

    /// <summary>Forgets all flashes that will still come, because their effects are gone.</summary>
    public void ForgetComing()
    {
        for (int index = 0; index < ages.Length; index++)
        {
            ages[index] = ages[index] < 0f ? float.PositiveInfinity : ages[index];
        }
    }

    /// <summary>Returns whether something may flash, and remembers it.</summary>
    /// <param name="moments">When it flashes, in seconds from now. Either all of them are allowed or none.</param>
    /// <param name="speed">How fast it runs. The moments come sooner in a faster one.</param>
    public bool TryBegin(ReadOnlySpan<float> moments, float speed = 1f)
    {
        foreach (float moment in moments)
        {
            if (!IsAllowed(-moment / speed))
            {
                return false;
            }
        }

        foreach (float moment in moments)
        {
            Remember(-moment / speed);
        }

        return true;
    }

    /// <summary>One flash more is allowed when every second in which it would lie has at most two others.</summary>
    private bool IsAllowed(float age)
    {
        if (IsSameAsAnother(age))
        {
            return true;
        }

        if (CountWithinSecondBefore(age) + 1 > EffectChecker.MostFlashesPerSecond)
        {
            return false;
        }

        foreach (float first in ages)
        {
            // Each flash that comes less than one second later ends another second in which the new one lies.
            if (first < age && age - first < OneSecond && CountWithinSecondBefore(first) + 1 > EffectChecker.MostFlashesPerSecond)
            {
                return false;
            }
        }

        return true;
    }

    private bool IsSameAsAnother(float age)
    {
        foreach (float other in ages)
        {
            if (MathF.Abs(other - age) <= EffectTimes.SameMoment)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Counts the flashes in the second that ends at a moment, with that moment.</summary>
    private int CountWithinSecondBefore(float age)
    {
        int count = 0;

        foreach (float other in ages)
        {
            count += other >= age && other - age < OneSecond ? 1 : 0;
        }

        return count;
    }

    private void Remember(float age)
    {
        if (!IsSameAsAnother(age))
        {
            ages[Array.IndexOf(ages, ages.Max())] = age;
        }
    }
}
