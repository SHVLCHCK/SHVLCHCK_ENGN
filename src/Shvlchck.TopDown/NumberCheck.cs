// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.TopDown;

/// <summary>Finds numbers that make no sense where they come in, before somebody walks by them.</summary>
internal static class NumberCheck
{
    public static void ThrowIfNotFinite(Vector2 value, string name)
    {
        if (!(float.IsFinite(value.X) && float.IsFinite(value.Y)))
        {
            throw new ArgumentException($"{name} is {value}, but both parts must be ordinary numbers.", name);
        }
    }

    public static void ThrowIfOutside(float value, float least, float most, string name)
    {
        if (!(value >= least && value <= most))
        {
            throw new ArgumentException($"{name} is {value}, but it must be from {least} to {most}.", name);
        }
    }
}
