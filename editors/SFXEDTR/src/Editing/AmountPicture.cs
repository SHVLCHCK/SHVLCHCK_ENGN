// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A small picture of a number: a line when it is always the same, a band when chance decides, and hills when it changes over time.</summary>
internal sealed class AmountPicture
{
    private const int MostColumns = 96;
    private const float LineHeight = 2f;

    /// <summary>How high a number without a curve is drawn, for the height of the picture.</summary>
    private const float UsualHeight = 0.7f;

    private readonly float[] heights = new float[MostColumns];
    private readonly bool isRange;
    private readonly float lowPart;

    /// <summary>Finds the heights once, so that drawing costs nothing.</summary>
    /// <param name="amount">The number.</param>
    /// <param name="points">Its curve, or null.</param>
    public AmountPicture(Amount amount, IReadOnlyList<CurvePoint>? points)
    {
        isRange = amount.IsRange;
        HasCurve = points is not null;
        float most = MathF.Max(MathF.Abs(amount.From), MathF.Abs(amount.To));

        // A range that goes from left to right, such as -90 to 90, is one whole band.
        lowPart = most > 0f && amount.From * amount.To > 0f ? MathF.Min(MathF.Abs(amount.From), MathF.Abs(amount.To)) / most : 0f;
        EffectCurve? curve = points is null ? null : new EffectCurve(points);
        float highest = MathF.Max(1f, points?.Max(point => point.Value) ?? 1f);

        for (int column = 0; column < MostColumns; column++)
        {
            heights[column] = curve is null ? UsualHeight : curve.GetValue(column / (MostColumns - 1f)) / highest;
        }
    }

    public bool HasCurve { get; }

    public void Paint(ToolScreen screen, ScreenArea area)
    {
        PanelColors colors = screen.Style.Colors;
        screen.PaintBox(area, colors.Field, hasRoundCorners: true);
        ScreenArea inner = area.Shrink(3f * screen.Scale);

        if (inner.IsEmpty)
        {
            return;
        }

        int columns = Math.Clamp((int)(inner.Width / (2f * screen.Scale)), 1, MostColumns);
        float width = inner.Width / columns;
        float line = LineHeight * screen.Scale;

        for (int column = 0; column < columns; column++)
        {
            float height = heights[columns == 1 ? 0 : column * (MostColumns - 1) / (columns - 1)] * inner.Height;
            float left = inner.Left + (column * width);

            if (HasCurve || isRange)
            {
                float low = isRange ? height * lowPart : 0f;
                screen.PaintBox(new ScreenArea(left, inner.Bottom - height, width, height - low), colors.On with { Alpha = 0.4f });
                screen.PaintBox(new ScreenArea(left, inner.Bottom - low, width, low), colors.On with { Alpha = isRange ? 0.15f : 0.4f });
            }

            screen.PaintBox(new ScreenArea(left, MathF.Min(inner.Bottom - height, inner.Bottom - line), width, line), colors.On);
        }
    }
}
