// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What may change in a variation, and how much.</summary>
/// <param name="Strength">How far everything goes, from just above 0 for a little to 1 for a lot.</param>
/// <param name="ChangesNumbers">Whether sizes, speeds and all other numbers change that have nothing to do with time.</param>
/// <param name="ChangesTimes">Whether it changes when parts begin and how long they last.</param>
/// <param name="ChangesColors">Whether colors change.</param>
internal sealed record VariationWishes(float Strength, bool ChangesNumbers = true, bool ChangesTimes = true, bool ChangesColors = true);

/// <summary>
/// Changes some numbers and colors of an effect by chance. It never changes names, parts or what a control does. Everything that it makes
/// passes the check of effects, and has at most a little more things at once than the original.
/// </summary>
internal sealed class VariationMaker
{
    /// <summary>A lot of strength makes a number at most about this many times as large, or as small.</summary>
    private const float LargestFactor = 2.4f;

    private const float LargestSizeFactor = 1.7f;

    /// <summary>How many more things there can be at once than in the original.</summary>
    private const float MostThingsFactor = 1.5f;

    private const int MostTries = 4;

    private static readonly string[] Times = ["start", "life", "seconds", "burstAfter", "repeatAfter", "moveSeconds"];
    private static readonly string[] HowMany = ["count", "perSecond"];

    /// <summary>Where something is and what it lands on fits its surroundings, and not only taste.</summary>
    private static readonly string[] Places = ["right", "up", "groundBelow", "aimDegrees", "raisedDegrees", "movesTo", "sharpUntil"];

    private readonly string text;
    private readonly ArtStyleName style;
    private readonly bool isOwnStyle;
    private readonly EffectFile file;
    private readonly IReadOnlyList<EffectNumber> numbers;
    private readonly IReadOnlySet<string> kept;
    private readonly float originalThings;

    /// <summary>The parts with the pieces of a figure, which must fit together to the whole figure.</summary>
    private readonly string[] ownPieces;

    /// <summary>Gets ready to make variations.</summary>
    /// <param name="text">The original, without mistakes.</param>
    /// <param name="style">The style in which it is seen. In another style than its own, numbers change only there.</param>
    /// <param name="kept">What stays as it is, as in <see cref="EffectDocument.Kept"/>.</param>
    public VariationMaker(string text, ArtStyleName style, IReadOnlySet<string> kept)
    {
        this.text = text;
        this.style = style;
        this.kept = kept;
        file = EffectDocument.Read(text);
        isOwnStyle = style == file.Style;
        numbers = EffectNumber.List(text, style);
        ownPieces = [.. (file.Parts ?? []).OfType<PiecesPart>().Where(part => part.Form == PieceForm.Own).Select(part => part.Id)];
        originalThings = CountThings(numbers.ToDictionary(number => number.Place, number => number.Amount));
    }

    /// <summary>Makes one variation.</summary>
    /// <param name="chance">The number for chance. The same one gives the same variation.</param>
    /// <param name="wishes">What may change.</param>
    /// <returns>The new text, or the original when everything that was tried had a mistake.</returns>
    public string Make(int chance, VariationWishes wishes)
    {
        for (int attempt = 0; attempt < MostTries; attempt++)
        {
            string changed = Change(new RandomNumbers(chance), wishes with { Strength = wishes.Strength / (1 << attempt) });

            if (EffectShelf.IsRight(changed))
            {
                return changed;
            }
        }

        return text;
    }

    /// <summary>Turns the hue of a color and makes it a little brighter or darker.</summary>
    internal static Color Shift(Color color, float degrees, float brightness)
    {
        Vector3 gray = Vector3.Normalize(Vector3.One);
        Quaternion turn = Quaternion.CreateFromAxisAngle(gray, float.DegreesToRadians(degrees));
        Vector3 turned = Vector3.Clamp(
            Vector3.Transform(new Vector3(color.Red, color.Green, color.Blue), turn) * brightness, Vector3.Zero, Vector3.One);
        return new Color(turned.X, turned.Y, turned.Z, color.Alpha);
    }

    /// <summary>Gives a factor around 1. Small changes come up more often than large ones.</summary>
    private static float ChooseFactor(RandomNumbers random, float strength, float largest)
    {
        float way = (random.NextFloat(-1f, 1f) + random.NextFloat(-1f, 1f)) / 2f;
        return MathF.Pow(largest, way * strength);
    }

    private string Change(RandomNumbers random, VariationWishes wishes)
    {
        Dictionary<string, Amount> amounts = numbers.ToDictionary(number => number.Place, number => number.Amount);

        foreach (EffectNumber number in numbers)
        {
            // Every number asks chance, also one that is kept. So locking one leaves the others as they were.
            bool isChosen = random.NextBool(0.4f + (0.4f * wishes.Strength));
            float factor = ChooseFactor(random, wishes.Strength, number.Name is "size" or "width" ? LargestSizeFactor : LargestFactor);

            if (isChosen && CanChange(number, wishes))
            {
                amounts[number.Place] = Multiply(number, number.Amount, factor);
            }
        }

        LimitThings(amounts);
        return WriteColors(WriteNumbers(amounts), random, wishes);
    }

    private bool CanChange(EffectNumber number, VariationWishes wishes)
    {
        bool isTime = Times.Contains(number.Name);
        return (isTime ? wishes.ChangesTimes : wishes.ChangesNumbers)
            && !Places.Contains(number.Name)
            && !(number.Name == "size" && ownPieces.Contains(number.Id))
            && !kept.Contains(number.Id)
            && !kept.Contains(number.Place);
    }

    private static Amount Multiply(EffectNumber number, Amount amount, float factor)
    {
        const int Digits = 3;
        return amount with { From = Limit(amount.From), To = Limit(amount.To) };

        float Limit(float value)
        {
            float changed = value * factor;

            // One rocket stays at least one.
            changed = number.IsWhole || number.Name == "count"
                ? MathF.Max(MathF.Min(1f, value), MathF.Round(changed))
                : MathF.Round(changed, Digits);
            return Math.Clamp(changed, number.Least, number.Most);
        }
    }

    /// <summary>Takes away things when there would be many more of them at once than in the original.</summary>
    private void LimitThings(Dictionary<string, Amount> amounts)
    {
        float most = originalThings * MostThingsFactor;
        float things = CountThings(amounts);

        if (things <= most)
        {
            return;
        }

        // What bursts out of something counts with both numbers, so a smaller step can be needed again.
        const int MostSteps = 8;

        for (int step = 0; step < MostSteps && things > most; step++)
        {
            foreach (EffectNumber number in numbers.Where(number => HowMany.Contains(number.Name) && !kept.Contains(number.Id) && !kept.Contains(number.Place)))
            {
                amounts[number.Place] = Multiply(number, amounts[number.Place], most / things);
            }

            things = CountThings(amounts);
        }

        if (things > most)
        {
            // Only times are left that let too many live together.
            foreach (EffectNumber number in numbers.Where(number => number.Name is "life" or "count" or "perSecond"))
            {
                amounts[number.Place] = number.Amount;
            }
        }
    }

    /// <summary>Estimates how many things are there at once, if all parts were at their fullest together.</summary>
    private float CountThings(Dictionary<string, Amount> amounts)
    {
        IReadOnlyList<EffectPart> parts = file.Parts ?? [];
        return parts.OfType<FlyingPart>().Sum(part => CountOf(part) * CountBeginnings(part.Id, depth: 0));

        float CountOf(FlyingPart part)
        {
            float life = amounts.GetValueOrDefault($"{part.Id}.life").To;
            return amounts.TryGetValue($"{part.Id}.count", out Amount count)
                ? count.To
                : amounts.GetValueOrDefault($"{part.Id}.perSecond").To * life;
        }

        float CountBeginnings(string id, int depth)
        {
            FlyingPart[] sources = [.. parts.OfType<FlyingPart>().Where(part => part.BurstInto?.Contains(id) ?? false)];
            return sources.Length == 0 || depth > parts.Count
                ? 1f
                : sources.Sum(source => CountOf(source) * CountBeginnings(source.Id, depth + 1));
        }
    }

    private string WriteNumbers(Dictionary<string, Amount> amounts)
    {
        EffectNumber[] changed = [.. numbers.Where(number => amounts[number.Place] != number.Amount)];

        if (isOwnStyle)
        {
            return EffectEdits.SetAmounts(text, changed.Select(number => (number, amounts[number.Place])));
        }

        string result = text;

        foreach (EffectNumber number in changed)
        {
            result = EffectEdits.SetForStyle(result, style, number.Place, amounts[number.Place]);
        }

        return result;
    }

    private string WriteColors(string changed, RandomNumbers random, VariationWishes wishes)
    {
        const float MostDegrees = 100f;
        const float MostOwnDegrees = 25f;
        const float MostBrightness = 1.3f;

        // All colors turn together, so what fitted together still does.
        float turn = random.NextFloat(-1f, 1f) * wishes.Strength * wishes.Strength * MostDegrees;

        foreach ((string color, Color before) in file.Colors)
        {
            float degrees = turn + (random.NextFloat(-1f, 1f) * wishes.Strength * MostOwnDegrees);
            float brightness = ChooseFactor(random, wishes.Strength, MostBrightness);

            if (wishes.ChangesColors && !kept.Contains($"#{color}"))
            {
                changed = EffectEdits.SetColor(changed, color, Shift(before, degrees, brightness));
            }
        }

        return changed;
    }
}
