// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A number of a part that says when it begins or how long it goes on, as the timeline shows and changes it.</summary>
/// <remarks>A simple control can multiply it. The timeline shows what then plays, and writes what gives that result.</remarks>
internal sealed class TimeValue
{
    private const int MostDecimals = 3;
    private readonly EffectNumber number;
    private readonly float factor;

    /// <param name="number">The number as it is written, for the style that is seen.</param>
    /// <param name="shown">What it is when the effect plays.</param>
    public TimeValue(EffectNumber number, Amount shown)
    {
        this.number = number;
        Shown = shown;
        factor = number.Amount.To > 0f && shown.To > 0f ? shown.To / number.Amount.To : 1f;
        ChangeName = $"{ValueNames.MakeReadable(number.Id)}: {ValueNames.Describe(number.Name)}";
    }

    /// <summary>What it is when the effect plays, in seconds.</summary>
    public Amount Shown { get; }

    /// <summary>What undo calls a change of it.</summary>
    public string ChangeName { get; }

    /// <summary>Moves both ends of the number to another time, such as for a beginning.</summary>
    public string Move(string text, ArtStyleName style, float from)
    {
        float wanted = MathF.Max(from, number.Least * factor);
        return Set(text, style, new Amount(wanted, wanted + Shown.To - Shown.From, Shown.Curve));
    }

    /// <summary>Changes the larger end, and the smaller one with it, such as for how long things live.</summary>
    public string Stretch(string text, ArtStyleName style, float to)
    {
        float share = Shown.To > 0f ? Shown.From / Shown.To : 1f;
        return Set(text, style, new Amount(to * share, to, Shown.Curve));
    }

    private string Set(string text, ArtStyleName style, Amount shown)
    {
        return EffectEdits.SetNumber(text, style, number, new Amount(Limit(shown.From), Limit(shown.To), shown.Curve));

        float Limit(float value)
        {
            return Math.Clamp((float)Math.Round(value / factor, MostDecimals), number.Least, number.Most);
        }
    }
}
