// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>Works out when the parts of an effect begin and end, which can depend on each other.</summary>
internal static class EffectTimes
{
    /// <summary>
    /// Sorts parts so that each one comes after the one that it waits for.
    /// </summary>
    /// <returns>The places of the parts in the list. Parts that wait for themselves are missing.</returns>
    public static IReadOnlyList<int> Sort(IReadOnlyList<EffectPart> parts)
    {
        List<int> sorted = [];
        HashSet<string> known = [];
        bool hasFoundOne = true;

        while (hasFoundOne)
        {
            hasFoundOne = false;

            for (int index = 0; index < parts.Count; index++)
            {
                string? awaited = parts[index].StartWith ?? parts[index].StartAfter;

                if (!sorted.Contains(index) && (awaited is null || known.Contains(awaited)))
                {
                    sorted.Add(index);
                    known.Add(parts[index].Id);
                    hasFoundOne = true;
                }
            }
        }

        return sorted;
    }

    /// <summary>Gives how long a part goes on at most, until nothing of it is left. It is infinite when only the game can end it.</summary>
    public static float GetLength(EffectPart part)
    {
        return part switch
        {
            ParticlesPart { Seconds: null, PerSecond: not null } => float.PositiveInfinity,
            ParticlesPart particles => (particles.Seconds ?? 0f) + particles.Life.To,
            LampPart lamp => lamp.Seconds ?? float.PositiveInfinity,
            BendPart bend => bend.Seconds ?? float.PositiveInfinity,
            FeelPart feel => feel.Seconds,
            _ => 0f,
        };
    }

    /// <summary>Gives when each part begins at the earliest, in seconds. A part that waits for the game has an infinite one.</summary>
    /// <param name="parts">Parts that do not wait for themselves.</param>
    public static float[] FindEarliestBegins(IReadOnlyList<EffectPart> parts)
    {
        float[] begins = new float[parts.Count];

        foreach (int index in Sort(parts))
        {
            EffectPart part = parts[index];
            float moment = 0f;

            if ((part.StartWith ?? part.StartAfter) is string awaitedId)
            {
                int awaited = parts.ToList().FindIndex(other => other.Id == awaitedId);
                moment = begins[awaited] + (part.StartAfter is null ? 0f : GetLength(parts[awaited]));
            }

            begins[index] = moment + (part.Start?.From ?? 0f);
        }

        return begins;
    }

    /// <summary>Counts the most flashes in any one second: the flashes of the picture, and lamps that are bright for a moment.</summary>
    /// <remarks>Whatever flashes at the same moment is one flash.</remarks>
    public static int CountMostFlashes(EffectFile file, Func<string, EffectCurve?> findCurve)
    {
        const float SameMoment = 0.05f;
        IReadOnlyList<EffectPart> parts = file.Parts ?? [];
        float[] begins = FindEarliestBegins(parts);
        List<float> moments = [];

        for (int index = 0; index < parts.Count; index++)
        {
            if (float.IsFinite(begins[index]))
            {
                moments.AddRange(FindFlashes(parts[index], findCurve).Select(moment => (begins[index] + moment) / (file.Speed ?? 1f)));
            }
        }

        moments.Sort();
        List<float> flashes = [];

        foreach (float moment in moments)
        {
            if (flashes.Count == 0 || moment - flashes[^1] > SameMoment)
            {
                flashes.Add(moment);
            }
        }

        return flashes.Count == 0 ? 0 : flashes.Max(first => flashes.Count(moment => moment >= first && moment < first + 1f));
    }

    private static IEnumerable<float> FindFlashes(EffectPart part, Func<string, EffectCurve?> findCurve)
    {
        return part switch
        {
            FeelPart { Flash: Amount { To: > 0f } } => [0f],
            LampPart { Seconds: float seconds, Strength.Curve: string curve } =>
                findCurve(curve)?.FindPeaks().Select(share => share * seconds) ?? [],
            LampPart { Seconds: not null } => [0f],
            _ => [],
        };
    }
}
