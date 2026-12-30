// 261229_code
// 261229_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>One line of the timeline: when a part begins and ends, and what somebody can change about it. All times are in seconds.</summary>
internal sealed record PartTime
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>What a hint says about it.</summary>
    public required string About { get; init; }

    /// <summary>When it begins at the earliest.</summary>
    public required float Begin { get; init; }

    /// <summary>When it begins at the latest, when chance decides.</summary>
    public required float LatestBegin { get; init; }

    /// <summary>Until when new things come, or its beginning when all of them come at once.</summary>
    public required float SteadyEnd { get; init; }

    /// <summary>When nothing of it is left.</summary>
    public required float End { get; init; }

    public required bool IsOff { get; init; }

    /// <summary>Its color, or null for something that has none.</summary>
    public required Color? Color { get; init; }

    /// <summary>What moving it changes, or null when it always begins with something else.</summary>
    public required TimeValue? Start { get; init; }

    /// <summary>What dragging the end of the steady time changes, or null.</summary>
    public required TimeValue? Steady { get; init; }

    /// <summary>What dragging its end changes, or null.</summary>
    public required TimeValue? Rest { get; init; }
}

/// <summary>Works out what the timeline shows. It is made anew only when the file changes.</summary>
internal sealed class PartTimes
{
    /// <summary>An effect that goes on by itself is shown for at least so long before the game ends it, in seconds.</summary>
    private const float LeastSecondsUntilEnd = 3f;

    private const float LeastLength = 0.2f;

    /// <summary>The room behind the last end, as a part of the whole length.</summary>
    private const float RoomBehind = 0.05f;

    private readonly IReadOnlyList<EffectPart> parts;
    private readonly EffectFile file;
    private readonly float[] begins;
    private readonly Dictionary<string, EffectNumber> numbers;

    /// <param name="text">The file.</param>
    /// <param name="style">The style in which the effect is seen.</param>
    public PartTimes(string text, ArtStyleName style)
    {
        file = EffectDocument.Adjust(text, style);
        parts = file.Parts ?? [];
        numbers = EffectNumber.List(text, style).Where(number => number.Group[0] == "parts").ToDictionary(number => number.Place, StringComparer.Ordinal);
        GameEnd = FindGameEnd(parts);
        begins = EffectTimes.FindEarliestBegins(parts, GameEnd ?? float.PositiveInfinity);
        float[] beginsInList = EffectTimes.FindEarliestBegins(parts);
        int[] order = [.. Enumerable.Range(0, parts.Count).OrderBy(index => beginsInList[index])];
        Rows = [.. order.Select(CreateRow)];
        Length = MathF.Max(LeastLength, Rows.Select(row => row.End).Append(GameEnd ?? 0f).Max() * (1f + RoomBehind));
    }

    /// <summary>The parts in the order of the list beside the timeline.</summary>
    public IReadOnlyList<PartTime> Rows { get; }

    /// <summary>
    /// Where the timeline shows that the game ends the effect, or null when the effect ends by itself. Nobody knows when a game does that, so
    /// the time waits there.
    /// </summary>
    public float? GameEnd { get; }

    /// <summary>How long the timeline is.</summary>
    public float Length { get; }

    /// <summary>Gives where the timeline shows a moment of the effect.</summary>
    /// <param name="ownSeconds">How long the effect has played, in its own time.</param>
    /// <param name="endedAt">When somebody ended it, or null.</param>
    public float FindShown(float ownSeconds, float? endedAt)
    {
        if (GameEnd is not float end)
        {
            return ownSeconds;
        }

        return endedAt is float ended && ownSeconds > ended ? end + ownSeconds - ended : MathF.Min(ownSeconds, end);
    }

    /// <summary>Finds the parts that move when one of them does: itself, and everything that waits for it or bursts out of it.</summary>
    public IReadOnlySet<string> FindMovedWith(string id)
    {
        HashSet<string> moved = [id];
        bool hasFoundOne = true;

        while (hasFoundOne)
        {
            hasFoundOne = false;

            foreach (EffectPart part in parts)
            {
                bool follows = moved.Contains(part.StartWith ?? part.StartAfter ?? (part as RibbonPart)?.Behind ?? "")
                    || parts.OfType<FlyingPart>().Any(source => moved.Contains(source.Id) && source.BurstInto?.Contains(part.Id) == true);
                hasFoundOne |= follows && moved.Add(part.Id);
            }
        }

        return moved;
    }

    private static float? FindGameEnd(IReadOnlyList<EffectPart> parts)
    {
        if (!parts.Any(part => float.IsInfinity(EffectTimes.GetLength(part))))
        {
            return null;
        }

        const float StepsInOneSecond = 2f;
        const float SecondsOfEndless = 1f;
        float[] begins = EffectTimes.FindEarliestBegins(parts);
        float latest = 0f;

        for (int index = 0; index < parts.Count; index++)
        {
            if (float.IsFinite(begins[index]))
            {
                float length = EffectTimes.GetLength(parts[index]);
                latest = MathF.Max(latest, begins[index] + (float.IsFinite(length) ? length : SecondsOfEndless));
            }
        }

        return MathF.Max(LeastSecondsUntilEnd, MathF.Ceiling(latest * StepsInOneSecond) / StepsInOneSecond);
    }

    private static float? GetSeconds(EffectPart part)
    {
        return part switch
        {
            FlyingPart flying => flying.Seconds,
            ShapePart shape => shape.Seconds,
            LampPart lamp => lamp.Seconds,
            BendPart bend => bend.Seconds,
            FeelPart feel => feel.Seconds,
            WordPart word => word.Seconds,
            LookPart look => look.Seconds,
            BeamPart beam => beam.Seconds,
            _ => null,
        };
    }

    /// <summary>Gives how long the last things of a part are there when nothing new comes.</summary>
    private static Amount? GetLife(EffectPart part)
    {
        return part switch
        {
            FlyingPart flying => flying.Life,
            RibbonPart ribbon => new Amount(ribbon.Life, ribbon.Life, null),
            _ => null,
        };
    }

    private PartTime CreateRow(int index)
    {
        EffectPart part = parts[index];
        Amount? life = GetLife(part);
        float? seconds = GetSeconds(part);
        EffectPart? carrier = part is RibbonPart { Behind: string behind } ? parts.First(other => other.Id == behind) : null;
        bool isEndless = float.IsInfinity(EffectTimes.GetLength(carrier ?? part));
        float begin = carrier is null ? begins[index] : begins[parts.ToList().IndexOf(carrier)];
        float steadyEnd = isEndless
            ? MathF.Max(begin, GameEnd ?? begin)
            : begin + (carrier is null ? seconds ?? 0f : EffectTimes.GetLength(carrier));
        float end = steadyEnd + (isEndless && carrier is FlyingPart flying ? flying.Life.To : 0f) + (life?.To ?? 0f);
        TimeValue? secondsValue = seconds is float known ? CreateValue(index, "seconds", new Amount(known, known, null)) : null;
        TimeValue? lifeValue = life is Amount lasting ? CreateValue(index, "life", lasting) : null;
        string name = ValueNames.MakeReadable(part.Id);
        return new PartTime
        {
            Id = part.Id,
            Name = name,
            About = Describe(part, name, carrier, isEndless, begin, end),
            Begin = begin,
            LatestBegin = begin + (part.Start is Amount start ? start.To - start.From : 0f),
            SteadyEnd = steadyEnd,
            End = end,
            IsOff = EffectTimes.IsOff(part),
            Color = FindColor(part),
            Start = carrier is null ? CreateValue(index, "start", part.Start ?? default) : null,
            Steady = lifeValue is null ? null : secondsValue,
            Rest = lifeValue ?? secondsValue,
        };
    }

    private TimeValue CreateValue(int index, string name, Amount shown)
    {
        string id = parts[index].Id;
        return new TimeValue(numbers.GetValueOrDefault($"{id}.{name}") ?? EffectNumber.CreateStart(index, id), shown);
    }

    private Color? FindColor(EffectPart part)
    {
        // Fire is known by its glow, and not by the smoke that it becomes.
        string? name = part.GetColorNames().OrderBy(use => use.ValueName == "glowColor" ? 0 : 1).Select(use => use.Color).FirstOrDefault(color => color is not null);
        return name is not null && file.Colors.TryGetValue(name, out Color color) ? color : null;
    }

    private string Describe(EffectPart part, string name, EffectPart? carrier, bool isEndless, float begin, float end)
    {
        string beginning = carrier is not null ? $"It follows \"{ValueNames.MakeReadable(carrier.Id)}\"."
            : EffectTimes.BeginsWithHit(part) ? "It begins each time something hits the effect, and is shown as if that were at once."
            : EffectTimes.IsBurstTarget(parts, part.Id) ? "It begins wherever something bursts into it, and is shown at the earliest moment."
            : (part.StartWith ?? part.StartAfter) is string awaited ? $"It waits for \"{ValueNames.MakeReadable(awaited)}\" and moves along with it."
            : "";
        string ending = isEndless ? "It goes on until the game ends the effect."
            : part is SoundPart ? "The timeline does not know how long a sound is."
            : part is MarkPart ? "The mark stays on the ground when the effect is over."
            : "";
        string times = string.Create(CultureInfo.InvariantCulture, $"{name}: {begin:0.##} to {end:0.##} seconds.");
        string hand = carrier is null ? "Drag it to move it, or its end to change how long it goes on." : "Drag its end to make the band longer.";
        return string.Join(' ', ((string[])[times, beginning, ending, hand]).Where(sentence => sentence.Length > 0));
    }
}
