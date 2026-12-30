// 261228_code
// 261228_documentation
namespace Shvlchck.Effects;

/// <summary>How much of something there is while it goes on. Between two points it goes straight.</summary>
internal sealed class EffectCurve(IReadOnlyList<CurvePoint> points)
{
    private readonly CurvePoint[] points = [.. points];

    /// <summary>Gives how much there is.</summary>
    /// <param name="share">How much of the time is over, from 0 to 1.</param>
    public float GetValue(float share)
    {
        if (share <= points[0].At)
        {
            return points[0].Value;
        }

        for (int index = 1; index < points.Length; index++)
        {
            CurvePoint next = points[index];

            if (share <= next.At)
            {
                CurvePoint last = points[index - 1];
                return float.Lerp(last.Value, next.Value, (share - last.At) / (next.At - last.At));
            }
        }

        return points[^1].Value;
    }

    /// <summary>Gives the moments at which it is higher than before and after, from 0 to 1. A lamp with this curve flashes then.</summary>
    public IEnumerable<float> FindPeaks()
    {
        const float LeastRise = 0.2f;
        float lowest = 0f;
        CurvePoint? highest = null;

        foreach (CurvePoint point in points)
        {
            if (point.Value >= (highest?.Value ?? (lowest + LeastRise)))
            {
                highest = point;
            }
            else if (highest is not null && point.Value <= highest.Value - LeastRise)
            {
                yield return highest.At;
                highest = null;
                lowest = point.Value;
            }
            else if (highest is null)
            {
                lowest = Math.Min(lowest, point.Value);
            }
        }

        if (highest is not null)
        {
            yield return highest.At;
        }
    }
}
