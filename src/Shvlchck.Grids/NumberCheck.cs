// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Grids;

/// <summary>Finds numbers that make no sense where they come in, before anything moves with them.</summary>
internal static class NumberCheck
{
    public static void ThrowIfOutside(float value, float least, float most, string name)
    {
        if (!(value >= least && value <= most))
        {
            throw new ArgumentException(
                FormattableString.Invariant($"{name} is {value}, but it must be from {least} to {most}."), name);
        }
    }

    public static void ThrowIfNotFinite(Vector2 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
        {
            throw new ArgumentException($"{name} is {value}, but both parts must be ordinary numbers.", name);
        }
    }

    /// <summary>For the time of a step, which must also be an ordinary number.</summary>
    public static void ThrowIfNotTime(float seconds, string name)
    {
        if (!float.IsFinite(seconds) || seconds < 0f)
        {
            throw new ArgumentOutOfRangeException(name, seconds, $"{name} must be an ordinary number of at least 0.");
        }
    }
}
