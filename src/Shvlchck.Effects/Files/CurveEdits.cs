// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>Changes the curves that belong to one effect in the text of its file. A usual curve is the same everywhere, so it never changes.</summary>
internal static class CurveEdits
{
    private const string Curves = "curves";

    /// <summary>
    /// Gives a number a course that somebody drew. Its own curve changes when no other number uses it. Otherwise the number gets a new one,
    /// so that nothing else in the effect changes.
    /// </summary>
    /// <param name="text">The file.</param>
    /// <param name="style">The style in which somebody sees the number.</param>
    /// <param name="number">The number.</param>
    /// <param name="points">At least two points in the order of the time.</param>
    public static string Draw(string text, ArtStyleName style, EffectNumber number, IReadOnlyList<CurvePoint> points)
    {
        EffectFile file = EffectText.ReadAsWritten(EffectEdits.ToContents(text));

        if (number.Amount.Curve is string known && file.Curves?.ContainsKey(known) == true && CountUses(file, known) <= 1)
        {
            return JsonTextPatch.Set(text, [Curves, known], Write(points));
        }

        string wanted = $"{number.Id} {char.ToUpperInvariant(number.Name[0])}{number.Name[1..]}";
        string name = PartEdits.CreateId(wanted, [.. LibraryValues.UsualCurves.Keys, .. file.Curves?.Keys ?? []], "curve");
        text = PartEdits.EnsureGroup(text, Curves, "styles", "parts");
        text = JsonTextPatch.Set(text, [Curves, name], Write(points));
        return EffectEdits.SetNumber(text, style, number, number.Amount with { Curve = name });
    }

    /// <summary>Counts how many numbers have a curve, also those that count only in one style.</summary>
    public static int CountUses(EffectFile file, string curve)
    {
        int inParts = (file.Parts ?? []).SelectMany(part => part.GetCurvedAmounts()).Count(value => value.Amount?.Curve == curve);
        int inStyles = (file.Styles?.Values ?? []).SelectMany(values => values.Values).Count(amount => amount.Curve == curve);
        return inParts + inStyles;
    }

    private static string Write(IReadOnlyList<CurvePoint> points)
    {
        StringBuilder text = new("[");

        foreach (CurvePoint point in points)
        {
            text.Append(text.Length > 1 ? ", " : "")
                .Append("{ \"at\": ").Append(EffectEdits.Write(point.At))
                .Append(", \"value\": ").Append(EffectEdits.Write(point.Value)).Append(" }");
        }

        return text.Append(']').ToString();
    }
}
