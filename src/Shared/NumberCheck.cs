// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck;

/// <summary>Finds numbers that make no sense where they come in, before they do damage that nobody can explain.</summary>
/// <remarks>Every library that needs it compiles this file into itself, so none has to depend on another one for it.</remarks>
internal static class NumberCheck
{
    public static void ThrowIfNotAboveZero(float value, string name)
    {
        if (!float.IsFinite(value) || value <= 0f)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be an ordinary number above 0.");
        }
    }

    /// <param name="value">The number.</param>
    /// <param name="name">Its name.</param>
    /// <param name="advice">A sentence that says what to do instead, or null when there is nothing to add.</param>
    public static void ThrowIfBelowZero(float value, string name, string? advice = null)
    {
        if (!float.IsFinite(value) || value < 0f)
        {
            string end = advice is null ? "" : $" {advice}";
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be an ordinary number of at least 0.{end}");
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

    public static void ThrowIfOutside(float value, float least, float most, string name)
    {
        // This is false also for something that is not a number.
        if (!(value >= least && value <= most))
        {
            throw new ArgumentException(
                FormattableString.Invariant($"{name} is {value}, but it must be from {least} to {most}."), name);
        }
    }

    public static void ThrowIfNotFinite(float value, string name)
    {
        if (!float.IsFinite(value))
        {
            throw new ArgumentException($"{name} is {value}, but it must be an ordinary number.", name);
        }
    }

    public static void ThrowIfNotFinite(Vector2 value, string name)
    {
        if (!(float.IsFinite(value.X) && float.IsFinite(value.Y)))
        {
            throw new ArgumentException($"{name} is {value}, but both parts must be ordinary numbers.", name);
        }
    }

    public static void ThrowIfNotFinite(Vector3 value, string name)
    {
        if (!(float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z)))
        {
            throw new ArgumentException($"{name} is {value}, but every part must be an ordinary number.", name);
        }
    }

    /// <summary>A direction may have any length, but not so little that nobody can say where it points.</summary>
    public static void ThrowIfNotDirection(Vector3 value, string name)
    {
        float length = value.Length();

        if (!float.IsFinite(length) || length < 0.000001f)
        {
            throw new ArgumentException($"{name} is {value}, which does not point anywhere. At least one part must not be 0.", name);
        }
    }

    /// <summary>A rotation of all zeros is what an unset value looks like, and it would flatten everything.</summary>
    public static void ThrowIfNotRotation(Quaternion value, string name)
    {
        float length = value.Length();

        if (!float.IsFinite(length) || length < 0.001f)
        {
            throw new ArgumentException(
                $"{name} is {value}, which is not a rotation. Use Quaternion.Identity for no rotation.", name);
        }
    }
}
