// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Draws the timeline. It makes new texts only when the scale changes.</summary>
internal sealed class TimelinePainter
{
    private const float LeastNumberDistance = 44f;
    private const float Inset = 4f;

    /// <summary>What has no length in the file, such as a sound, still needs something that can be seen and held.</summary>
    private const float LeastBarWidth = 5f;

    /// <summary>How solid the parts of a bar are: where chance decides whether it is there yet, and where the last things fade.</summary>
    private const float ChanceStrength = 0.35f;
    private const float RestStrength = 0.5f;
    private const float OffStrength = 0.25f;

    private TimeScale scale;
    private float step;
    private string[] numbers = [];

    /// <summary>Takes over where the moments are. Call it before anything is painted.</summary>
    public void Fit(ToolScreen screen, TimeScale fitting)
    {
        float wanted = fitting.FindStep(LeastNumberDistance * screen.Scale);

        if (fitting.Length != scale.Length || wanted != step)
        {
            step = wanted;
            numbers = [.. Enumerable.Range(0, 1 + (int)(fitting.Length / step))
                .Select(index => (index * step).ToString("0.##", CultureInfo.InvariantCulture))];
        }

        scale = fitting;
    }

    /// <summary>Paints the numbers of the seconds.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="area">Where they go.</param>
    /// <param name="hasName">Whether there is room for saying what the numbers are.</param>
    /// <param name="times">What the timeline shows.</param>
    /// <param name="now">Where the effect is, or null.</param>
    public void PaintSeconds(ToolScreen screen, ScreenArea area, bool hasName, PartTimes times, float? now)
    {
        PanelColors colors = screen.Style.Colors;
        float top = area.Center.Y - (screen.MeasureText("0").Y / 2f);

        if (hasName)
        {
            screen.PaintText("Seconds", new Vector2(area.Left + (Inset * screen.Scale), top), colors.FaintText);
        }

        for (int index = 0; index < numbers.Length; index++)
        {
            float place = scale.FindPlace(index * step);
            float mark = Inset * screen.Scale;
            PaintLine(screen, place, area.Bottom - mark, area.Bottom, colors.FaintText);
            screen.PaintText(numbers[index], new Vector2(MathF.Round(place + (mark / 2f)), top), colors.FaintText);
        }

        PaintEndAndNow(screen, area, times, now);

        if (now is float seconds)
        {
            // Something to hold, although one can drag anywhere.
            const float KnobWidth = 9f;
            float width = KnobWidth * screen.Scale;
            screen.PaintBox(
                new ScreenArea(scale.FindPlace(seconds) - (width / 2f), area.Bottom - width, width, width), colors.On, hasRoundCorners: true);
        }
    }

    /// <summary>Paints one line with the name of the part and its bar.</summary>
    public void PaintRow(ToolScreen screen, ScreenArea line, PartTime row, bool isChosen, TimelineGrip grip)
    {
        PanelColors colors = screen.Style.Colors;
        float inset = Inset * screen.Scale;
        Color ground = isChosen ? colors.Pressed : colors.Background;
        screen.PaintBox(line, ground);
        float top = MathF.Round(line.Center.Y - (screen.MeasureText(row.Name).Y / 2f));
        screen.PaintText(row.Name, new Vector2(line.Left + inset, top), row.IsOff ? colors.FaintText : colors.Text);

        // A long name ends where the bars begin.
        screen.PaintBox(ScreenArea.FromSides(scale.Left - inset, line.Top, line.Right, line.Bottom), ground);

        for (int index = 0; index < numbers.Length; index++)
        {
            PaintLine(screen, scale.FindPlace(index * step), line.Top, line.Bottom, colors.Line);
        }

        PaintBar(screen, line, row, isChosen, grip);
    }

    /// <summary>Paints the lines that run through all bars: where the game ends the effect, and where the effect is now.</summary>
    public void PaintLines(ToolScreen screen, ScreenArea area, PartTimes times, float? now)
    {
        PaintEndAndNow(screen, area, times, now);
    }

    private void PaintEndAndNow(ToolScreen screen, ScreenArea area, PartTimes times, float? now)
    {
        PanelColors colors = screen.Style.Colors;

        if (times.GameEnd is float end)
        {
            PaintLine(screen, scale.FindPlace(end), area.Top, area.Bottom, colors.Focus);
        }

        if (now is float seconds)
        {
            // Wider than the lines of the seconds, so that nobody mixes them up.
            const float NowWidth = 2f;
            float width = NowWidth * screen.Scale;
            screen.PaintBox(new ScreenArea(MathF.Round(scale.FindPlace(seconds) - (width / 2f)), area.Top, width, area.Height), colors.On);
        }
    }

    private void PaintBar(ToolScreen screen, ScreenArea line, PartTime row, bool isChosen, TimelineGrip grip)
    {
        const float FrameWidth = 1.5f;
        PanelColors colors = screen.Style.Colors;
        float inset = Inset * screen.Scale;
        float frame = FrameWidth * screen.Scale;
        float begin = scale.FindPlace(row.Begin);
        float end = MathF.Max(scale.FindPlace(row.End), begin + (LeastBarWidth * screen.Scale));
        float steady = Math.Clamp(scale.FindPlace(row.SteadyEnd), begin, end);
        ScreenArea bar = ScreenArea.FromSides(begin, line.Top + inset, end, line.Bottom - inset);

        // Dark smoke could not be seen on the dark ground, so every color gets lighter.
        const float Lighter = 0.35f;
        Color color = Color.Blend(row.Color is Color own ? own with { Alpha = 1f } : colors.FaintText, colors.Text, Lighter);
        float strength = row.IsOff ? OffStrength : 1f;

        if (isChosen)
        {
            screen.PaintBox(bar.Shrink(-frame), colors.Text);
            screen.PaintBox(bar, colors.Background);
        }

        // What comes all at once has no steady time, so its whole bar is the time of the things.
        bool isAllAtOnce = steady <= begin;
        float latest = Math.Clamp(scale.FindPlace(row.LatestBegin), begin, end);
        PaintPiece(begin, isAllAtOnce ? end : steady, isAllAtOnce ? RestStrength : 1f);
        PaintPiece(isAllAtOnce ? end : steady, end, RestStrength);

        if (latest > begin)
        {
            screen.PaintBox(bar with { Width = latest - begin }, colors.Background with { Alpha = 1f - ChanceStrength });
        }

        if (grip is TimelineGrip.End or TimelineGrip.Steady)
        {
            PaintLine(screen, grip == TimelineGrip.End ? end : steady, line.Top, line.Bottom, colors.Text);
        }

        void PaintPiece(float from, float to, float share)
        {
            screen.PaintBox(ScreenArea.FromSides(from, bar.Top, to, bar.Bottom), color with { Alpha = share * strength });
        }
    }

    private static void PaintLine(ToolScreen screen, float place, float top, float bottom, Color color)
    {
        float width = MathF.Max(1f, MathF.Round(screen.Scale));
        screen.PaintBox(ScreenArea.FromSides(MathF.Round(place), top, MathF.Round(place) + width, bottom), color);
    }
}
