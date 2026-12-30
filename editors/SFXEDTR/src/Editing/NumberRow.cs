// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A number of an effect with the texts and the picture that are shown. They are made only when the file changes.</summary>
internal sealed class NumberRow
{
    private static readonly string[] CurveNames = [.. LibraryValues.UsualCurves.Keys];

    /// <summary>Makes a row.</summary>
    /// <param name="number">The number.</param>
    /// <param name="file">The effect that it belongs to.</param>
    /// <param name="canRemove">Whether somebody can take it away.</param>
    public NumberRow(EffectNumber number, EffectFile file, bool canRemove)
    {
        Number = number;
        CanRemove = canRemove;
        About = ValueNames.Explain(number.About);
        PartName = ValueNames.MakeReadable(number.Id);
        ShownName = ValueNames.DescribeNumber(number.Group[0], number.Name);
        FromName = $"##{number.Place} from";
        ToName = $"##{number.Place} to";
        ChangeName = $"{PartName}: {ShownName}";
        string? curve = number.Amount.Curve;
        Curves = [.. CurveNames, .. (file.Curves?.Keys ?? []).Where(name => !CurveNames.Contains(name))];
        CurveChoices = ["Stays the same", .. Curves.Select(ValueNames.MakeReadable), "Draw a new one"];
        Points = curve is null ? null : file.Curves?.GetValueOrDefault(curve) ?? LibraryValues.UsualCurves.GetValueOrDefault(curve);
        Curve = curve is null ? 0 : 1 + Array.IndexOf(Curves, curve);
        Picture = new AmountPicture(number.Amount, Points);
        Control = 1 + (file.Controls ?? []).ToList().FindIndex(control => control.Changes.Contains(number.Place));
        ControlChoices =
        [
            "None",
            .. (file.Controls ?? []).Select(control => control.Name),
            .. (file.Controls?.Count ?? 0) < EffectChecker.MostControls ? (string[])["A new one"] : [],
        ];
    }

    public EffectNumber Number { get; }

    public Amount Amount => Number.Amount;

    public bool CanRemove { get; }

    /// <summary>What it does, in the words of the editor.</summary>
    public string About { get; }

    public string PartName { get; }

    public string ShownName { get; }

    public string FromName { get; }

    public string ToName { get; }

    /// <summary>What undo calls a change of it.</summary>
    public string ChangeName { get; }

    public AmountPicture Picture { get; }

    /// <summary>The curves that it can have, by their names in the file.</summary>
    public string[] Curves { get; }

    /// <summary>The points of its curve, or null when it stays the same.</summary>
    public IReadOnlyList<CurvePoint>? Points { get; }

    /// <summary>What can be chosen for its course over time. The first choice is no curve, and the last one a new curve.</summary>
    public string[] CurveChoices { get; }

    public int Curve { get; }

    public string[] ControlChoices { get; }

    /// <summary>The simple control that changes it, counted from 1, or 0 for none.</summary>
    public int Control { get; }

    /// <summary>How far one press of a key goes: about a tenth of the size of the number.</summary>
    public float Step
    {
        get
        {
            const float UsualStep = 0.1f;
            float size = MathF.Max(MathF.Abs(Amount.From), MathF.Abs(Amount.To));

            if (Number.IsWhole)
            {
                return 1f;
            }

            return size == 0f ? UsualStep : MathF.Pow(10f, MathF.Floor(MathF.Log10(size)) - 1f);
        }
    }
}
