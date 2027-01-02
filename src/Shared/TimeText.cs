// 270101_code
// 270101_documentation
using System.Globalization;

namespace Shvlchck;

/// <summary>Writes a time the way players read it, such as 1:05.23.</summary>
/// <remarks>Every library that needs it compiles this file into itself, so none has to depend on another one for it.</remarks>
internal static class TimeText
{
    /// <summary>Writes a time in seconds. It is never rounded up, so nobody seems to be slower than the clock said.</summary>
    public static string Write(double seconds)
    {
        // A little is added, because 1.13 seconds are 1.1299999 in the computer.
        long hundredths = (long)Math.Floor((Math.Abs(seconds) * 100.0) + 0.0001);
        string sign = seconds < 0.0 ? "-" : string.Empty;
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}");
    }
}
