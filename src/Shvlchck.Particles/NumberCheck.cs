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

    public static void ThrowIfNotFinite(Vector3 value, string name)
    {
        if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(value)))
        {
            throw new ArgumentException($"{name} is {value}, but every part must be an ordinary number.", name);
        }
    }
}
