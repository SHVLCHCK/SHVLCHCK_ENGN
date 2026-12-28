// 261228_code
// 261228_documentation
namespace Shvlchck.Effects;

/// <summary>Finds values of parts that do not go together, such as a ring width for a star. All ids that the parts name exist.</summary>
internal static class PartChecker
{
    /// <param name="parts">All parts of an effect.</param>
    /// <param name="addProblem">Gets the place of each mistake in the file, and what is wrong.</param>
    public static void Check(IReadOnlyList<EffectPart> parts, Action<string, string> addProblem)
    {
        for (int index = 0; index < parts.Count; index++)
        {
            string path = $"parts[{index}]";
            CheckValues(parts[index], path, addProblem);

            if (parts[index] is FlyingPart flying)
            {
                CheckFlying(flying, path, addProblem);
            }

            if (EffectTimes.IsBurstTarget(parts, parts[index].Id))
            {
                CheckBurstTarget(parts, parts[index], path, addProblem);
            }

            if (parts[index] is RibbonPart ribbon)
            {
                CheckRibbon(parts, ribbon, index, path, addProblem);
            }
        }
    }

    private static void CheckValues(EffectPart part, string path, Action<string, string> addProblem)
    {
        switch (part)
        {
            case FlyingPart flying when flying.Count is null == flying.PerSecond is null:
                addProblem(path, $"'{path}' needs either 'count' for a certain number, or 'perSecond' for a stream, and not both.");
                break;

            case FeelPart { Shake: null, Flash: null }:
                addProblem(path, $"'{path}' has neither 'shake' nor 'flash', so nobody feels it. Add one of them.");
                break;

            case FeelPart { Flash: null, Color: not null }:
                addProblem($"{path}.color", $"'{path}.color' is only for a flash, and there is none. Remove it, or add 'flash'.");
                break;

            case LampPart { Flicker: null, ChangesPerSecond: not null }:
                addProblem($"{path}.changesPerSecond", $"'{path}.changesPerSecond' is only for a light that flickers. Remove it, or add 'flicker'.");
                break;

            case LampPart { ConeDegrees: null } lamp when FindValueOfCone(lamp) is string name:
                addProblem($"{path}.{name}", $"'{path}.{name}' is only for a cone of light. Remove it, or add 'coneDegrees'.");
                break;

            case BendPart { Form: not BendForm.Ring, RingWidth: not null }:
                addProblem($"{path}.ringWidth", $"'{path}.ringWidth' is only for a ring. Remove it, or change 'form'.");
                break;

            case BendPart { Form: not BendForm.Heat, WaveLength: not null }:
                addProblem($"{path}.waveLength", $"'{path}.waveLength' is only for heat. Remove it, or change 'form'.");
                break;

            case ShapePart { Form: not ShapeForm.Ring, RingWidth: not null }:
                addProblem($"{path}.ringWidth", $"'{path}.ringWidth' is only for a ring. Remove it, or change 'form'.");
                break;

            case ShapePart { Form: not ShapeForm.Star, Rays: not null }:
                addProblem($"{path}.rays", $"'{path}.rays' is only for a star. Remove it, or change 'form'.");
                break;

            case PuffsPart { Heat: not null, GlowColor: null }:
                addProblem($"{path}.heat", $"'{path}.heat' needs a color for the fire. Add 'glowColor'.");
                break;

            case PuffsPart { Heat: null, GlowColor: not null } or PuffsPart { Heat: null, HotColor: not null }:
                string color = ((PuffsPart)part).GlowColor is null ? "hotColor" : "glowColor";
                addProblem($"{path}.{color}", $"'{path}.{color}' is only for fire, and this is smoke. Add 'heat', or remove it.");
                break;
        }
    }

    /// <summary>Gives the name of a value that only a cone needs, or null when the lamp has none.</summary>
    private static string? FindValueOfCone(LampPart lamp)
    {
        return lamp switch
        {
            { ConeSoftness: not null } => "coneSoftness",
            { RaisedDegrees: not null } => "raisedDegrees",
            { AimDegrees: not null } => "aimDegrees",
            _ => null,
        };
    }

    private static void CheckFlying(FlyingPart part, string path, Action<string, string> addProblem)
    {
        if (part.Bounce is not null && part.GroundBelow is null)
        {
            addProblem($"{path}.bounce", $"'{path}.bounce' needs a ground. Say with 'groundBelow' how far below the effect it is.");
        }

        if (part.BurstAfter is not null && part.BurstInto is null)
        {
            addProblem($"{path}.burstAfter", $"'{path}.burstAfter' needs 'burstInto', which says into what they burst.");
        }

        if (part.BurstAfter is { } after && after.From > part.Life.To)
        {
            addProblem($"{path}.burstAfter", $"'{path}.burstAfter' is longer than 'life', so none of them would ever burst. Make it shorter.");
        }
    }

    /// <summary>A part into which others burst can begin many times, so it must have a certain size and an end.</summary>
    private static void CheckBurstTarget(IReadOnlyList<EffectPart> parts, EffectPart part, string path, Action<string, string> addProblem)
    {
        string name = $"Another part bursts into \"{part.Id}\"";

        if (part.StartWith is not null || part.StartAfter is not null)
        {
            string value = part.StartWith is null ? "startAfter" : "startWith";
            addProblem($"{path}.{value}", $"{name}, so that is when it begins. Remove '{path}.{value}'. 'start' can make it wait.");
        }

        if (part is FlyingPart { Count: null } or FlyingPart { Seconds: not null })
        {
            addProblem(path, $"{name}, so all of them must begin at once. Give it 'count', without 'perSecond' and 'seconds'.");
        }

        if (part is RibbonPart)
        {
            addProblem(path, $"{name}, but a ribbon needs something to follow. Write into 'behind' of the ribbon what that is.");
        }
        else if (part is not FlyingPart && float.IsInfinity(EffectTimes.GetLength(part)))
        {
            string reason = part is SoundPart ? "Remove 'repeatAfter'" : "Give it 'seconds'";
            addProblem(path, $"{name}, so it must end by itself. {reason}.");
        }

        if (parts.FirstOrDefault(other => other.StartWith == part.Id || other.StartAfter == part.Id) is EffectPart waiting)
        {
            addProblem(path, $"{name}, so it can begin many times, and \"{waiting.Id}\" cannot wait for it. Let it wait for another part.");
        }
    }

    private static void CheckRibbon(
        IReadOnlyList<EffectPart> parts, RibbonPart ribbon, int index, string path, Action<string, string> addProblem)
    {
        if (ribbon.Behind is not null && parts.Take(index).OfType<RibbonPart>().Any(other => other.Behind == ribbon.Behind))
        {
            addProblem($"{path}.behind", $"\"{ribbon.Behind}\" has a ribbon behind it already. Only one can be there.");
        }

        if (ribbon.Behind is not null && (ribbon.Start ?? default).To > 0f)
        {
            addProblem($"{path}.start", $"'{path}' begins with each thing of \"{ribbon.Behind}\". Remove 'start'.");
        }
    }
}
