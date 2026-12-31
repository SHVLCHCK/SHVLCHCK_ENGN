// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>
/// A value that goes softly through the places that a movement names. It rests at each turning point and never goes beyond one, so that a foot never
/// sinks into the ground between two poses.
/// </summary>
internal sealed class PoseCurve
{
    private readonly float[] moments;
    private readonly Vector3[] values;
    private readonly Vector3[] slopes;

    /// <param name="points">The moments from 0 to 1, in order, and the value at each. There is at least one.</param>
    /// <param name="repeats">Whether the end goes on with the beginning.</param>
    public PoseCurve(IReadOnlyList<(float Moment, Vector3 Value)> points, bool repeats)
    {
        List<(float Moment, Vector3 Value)> all = [.. points];

        if (repeats)
        {
            // One place on each side of the round, so that the curve knows how it goes on.
            (float Moment, Vector3 Value) first = points[0];
            (float Moment, Vector3 Value) last = points[^1];
            bool isClosed = first.Moment == 0f && last.Moment == 1f && points.Count > 1;
            (float Moment, Vector3 Value) before = isClosed ? points[^2] : last;
            (float Moment, Vector3 Value) after = isClosed ? points[1] : first;
            all.Insert(0, (before.Moment - 1f, before.Value));
            all.Add((after.Moment + 1f, after.Value));
        }

        moments = [.. all.Select(point => point.Moment)];
        values = [.. all.Select(point => point.Value)];
        slopes = new Vector3[values.Length];

        for (int index = 1; index < values.Length - 1; index++)
        {
            Vector3 before = (values[index] - values[index - 1]) / (moments[index] - moments[index - 1]);
            Vector3 after = (values[index + 1] - values[index]) / (moments[index + 1] - moments[index]);
            slopes[index] = new Vector3(FindSlope(before.X, after.X), FindSlope(before.Y, after.Y), FindSlope(before.Z, after.Z));
        }
    }

    /// <summary>Gives the value at a moment. Before the first place and after the last one, it stays the same.</summary>
    public Vector3 Get(float moment)
    {
        if (moment <= moments[0])
        {
            return values[0];
        }

        int next = 1;

        while (next < moments.Length && moments[next] < moment)
        {
            next++;
        }

        if (next == moments.Length)
        {
            return values[^1];
        }

        float length = moments[next] - moments[next - 1];
        float share = (moment - moments[next - 1]) / length;
        float squared = share * share;
        float cubed = squared * share;
        return (values[next - 1] * ((2f * cubed) - (3f * squared) + 1f))
            + (slopes[next - 1] * (length * (cubed - (2f * squared) + share)))
            + (values[next] * ((3f * squared) - (2f * cubed)))
            + (slopes[next] * (length * (cubed - squared)));
    }

    /// <summary>At a turning point the slope is 0. Between two slopes in the same direction, the flatter one counts more.</summary>
    private static float FindSlope(float before, float after)
    {
        return before * after <= 0f ? 0f : 2f * before * after / (before + after);
    }
}
