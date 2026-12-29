// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>Works out when the parts of an effect begin and end, which can depend on each other.</summary>
internal static class EffectTimes
{
    /// <summary>Whatever flashes so close together looks like one flash, in seconds.</summary>
    public const float SameMoment = 0.05f;

    /// <summary>
    /// Sorts parts so that each one comes after those that it waits for: the one that it names, and those that burst into it.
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
                bool isKnown = (awaited is null || known.Contains(awaited))
                    && FindSources(parts, parts[index].Id).All(source => sorted.Contains(source));

                if (!sorted.Contains(index) && isKnown)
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
    /// <remarks>A mark belongs to the ground as soon as it is there, so the effect does not wait for it.</remarks>
    public static float GetLength(EffectPart part)
    {
        return part switch
        {
            FlyingPart { Seconds: null, PerSecond: not null } => float.PositiveInfinity,
            FlyingPart flying => (flying.Seconds ?? 0f) + flying.Life.To,
            ShapePart shape => shape.Seconds ?? float.PositiveInfinity,
            RibbonPart { Behind: null } => float.PositiveInfinity,
            SoundPart { RepeatAfter: not null } => float.PositiveInfinity,
            LampPart lamp => lamp.Seconds ?? float.PositiveInfinity,
            BendPart bend => bend.Seconds ?? float.PositiveInfinity,
            FeelPart feel => feel.Seconds,
            WordPart word => word.Seconds,
            LookPart look => look.Seconds ?? float.PositiveInfinity,
            BeamPart beam => beam.Seconds ?? float.PositiveInfinity,
            _ => 0f,
        };
    }

    /// <summary>Whether somebody switched a part off.</summary>
    public static bool IsOff(EffectPart part)
    {
        return part.IsOff ?? false;
    }

    /// <summary>Whether another part bursts into this one, or a hit lets it begin. It then does not begin by itself.</summary>
    public static bool IsBurstTarget(IReadOnlyList<EffectPart> parts, string id)
    {
        return FindSources(parts, id).Any() || parts.Any(part => part.Id == id && BeginsWithHit(part));
    }

    /// <summary>Whether a part begins each time something hits the effect.</summary>
    public static bool BeginsWithHit(EffectPart part)
    {
        return part.OnHit ?? false;
    }

    /// <summary>Gives when each part begins at the earliest, in seconds. A part that waits for the game has an infinite one.</summary>
    /// <param name="parts">Parts that do not wait for themselves.</param>
    /// <param name="gameEnd">When the game ends the effect, in seconds. Without it, the game never does.</param>
    public static float[] FindEarliestBegins(IReadOnlyList<EffectPart> parts, float gameEnd = float.PositiveInfinity)
    {
        return FindBegins(
            parts,
            GetLength,
            source => MathF.Min(source.BurstAfter?.From ?? source.Life.From, source.Life.From),
            start => start.From,
            moments => moments.Min(),
            gameEnd);
    }

    /// <summary>Gives when nothing of an effect is left at the latest, in seconds. It is infinite when only the game can end it.</summary>
    /// <param name="parts">Parts that do not wait for themselves.</param>
    public static float FindLatestEnd(IReadOnlyList<EffectPart> parts)
    {
        float[] begins = FindBegins(parts, GetLength, GetLength, start => start.To, moments => moments.Max(), float.PositiveInfinity);
        return parts.Select((part, index) => begins[index] + (IsOff(part) ? 0f : GetLength(part) + GetLengthOfRibbon(parts, part))).Max();
    }

    /// <summary>Counts the most flashes in any one second: the flashes of the picture, and lamps that are bright for a moment.</summary>
    /// <remarks>
    /// Whatever flashes at the same moment is one flash. Parts into which others burst are not counted, because nobody knows how many there will
    /// be. The player leaves out those that are too many.
    /// </remarks>
    public static int CountMostFlashes(EffectFile file, Func<string, EffectCurve?> findCurve)
    {
        IReadOnlyList<EffectPart> parts = file.Parts ?? [];
        float[] begins = FindEarliestBegins(parts);
        List<float> moments = [];

        for (int index = 0; index < parts.Count; index++)
        {
            if (float.IsFinite(begins[index]) && !IsOff(parts[index]) && !IsBurstTarget(parts, parts[index].Id))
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

    /// <summary>Gives the moments at which a part flashes, in seconds after its beginning.</summary>
    /// <remarks>A small glow is only a spot of light, but a large one covers the view for a moment.</remarks>
    public static IEnumerable<float> FindFlashes(EffectPart part, Func<string, EffectCurve?> findCurve)
    {
        const float SmallestFlash = 3f;

        return part switch
        {
            ShapePart { Form: ShapeForm.Glow, Seconds: float seconds, Size.To: >= SmallestFlash } shape =>
                shape.Opacity?.Curve is string curve ? findCurve(curve)?.FindPeaks().Select(share => share * seconds) ?? [] : [0f],
            FeelPart { Flash: Amount { To: > 0f } } or FeelPart { BlackAndWhite: Amount { To: > 0f } } => [0f],
            LampPart { Seconds: float seconds, Strength.Curve: string curve } =>
                findCurve(curve)?.FindPeaks().Select(share => share * seconds) ?? [],
            LampPart { Seconds: not null } => [0f],
            BeamPart { Form: BeamForm.Lightning, Seconds: float seconds } beam =>
                beam.Opacity?.Curve is string curve ? findCurve(curve)?.FindPeaks().Select(share => share * seconds) ?? [] : [0f],
            _ => [],
        };
    }

    /// <summary>Gives the places of the parts whose things burst into a part.</summary>
    private static IEnumerable<int> FindSources(IReadOnlyList<EffectPart> parts, string id)
    {
        return Enumerable.Range(0, parts.Count).Where(index => parts[index] is FlyingPart { BurstInto: { } targets } && targets.Contains(id));
    }

    private static float GetLengthOfRibbon(IReadOnlyList<EffectPart> parts, EffectPart part)
    {
        return parts.OfType<RibbonPart>().Where(ribbon => ribbon.Behind == part.Id && !IsOff(ribbon)).Select(ribbon => ribbon.Life).DefaultIfEmpty(0f).Max();
    }

    /// <summary>Gives when each part begins. The functions decide whether that is the earliest or the latest moment.</summary>
    private static float[] FindBegins(
        IReadOnlyList<EffectPart> parts,
        Func<EffectPart, float> getLength,
        Func<FlyingPart, float> getSecondsToBurst,
        Func<Amount, float> chooseStart,
        Func<IEnumerable<float>, float> chooseMoment,
        float gameEnd)
    {
        float[] begins = new float[parts.Count];

        foreach (int index in Sort(parts))
        {
            EffectPart part = parts[index];
            float moment = 0f;

            if ((part.StartWith ?? part.StartAfter) is string awaitedId)
            {
                int awaited = parts.ToList().FindIndex(other => other.Id == awaitedId);
                moment = part.StartAfter is null ? begins[awaited] : FindEnd(parts[awaited], begins[awaited], getLength(parts[awaited]), gameEnd);
            }
            else if (FindSources(parts, part.Id).Any())
            {
                moment = chooseMoment(FindSources(parts, part.Id).Select(source => begins[source] + getSecondsToBurst((FlyingPart)parts[source])));
            }

            begins[index] = moment + (part.Start is Amount start ? chooseStart(start) : 0f);
        }

        return begins;
    }

    /// <summary>Gives when a part is over. One without an end stops with the game, and its last things then live on for their time.</summary>
    private static float FindEnd(EffectPart part, float begin, float length, float gameEnd)
    {
        return float.IsFinite(length) ? begin + length : MathF.Max(begin, gameEnd) + ((part as FlyingPart)?.Life.To ?? 0f);
    }
}
