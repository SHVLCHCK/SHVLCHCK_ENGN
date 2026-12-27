// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Particles;

/// <summary>Finds numbers that make no sense where they come in, before anything is drawn with them.</summary>
internal static class NumberCheck
{
    public static void ThrowIfNotAboveZero(float value, string name)
    {
        if (!float.IsFinite(value) || value <= 0f)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be an ordinary number above 0.");
        }
    }

    public static void ThrowIfBelowZero(float value, string name)
    {
        if (!float.IsFinite(value) || value < 0f)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be an ordinary number of at least 0.");
        }
    }

    /// <summary>For a share of something, from none of it to all of it.</summary>
    public static void ThrowIfNotPart(float value, string name)
    {
        // This is false also for something that is not a number.
        if (!(value >= 0f && value <= 1f))
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be a number from 0 to 1.");
        }
    }

    public static void ThrowIfNotFinite(float value, string name)
    {
        if (!float.IsFinite(value))
        {
            throw new ArgumentException($"{name} is {value}, but it must be an ordinary number.", name);
        }
    }

    public static void ThrowIfNotFinite(Vector3 value, string name)
    {
        if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(value)))
        {
            throw new ArgumentException($"{name} is {value}, but every part must be an ordinary number.", name);
        }
    }
}
