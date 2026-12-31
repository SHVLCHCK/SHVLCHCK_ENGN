// 261230_code
// 261230_documentation
namespace Shvlchck.Videos.Mp4;

/// <summary>All pictures or all sound of a video file.</summary>
/// <param name="Coding">The four letters that say how it is compressed, such as <c>av01</c>.</param>
/// <param name="UnitsPerSecond">How many units of time make one second.</param>
/// <param name="Length">How long the track is, in its units.</param>
/// <param name="FirstShown">The place in the track, in its units, from which on it is shown or heard. What is before only warms up a decoder.</param>
/// <param name="Samples">The parts in the order in which they are decoded.</param>
internal sealed record Mp4Track(string Coding, int UnitsPerSecond, long Length, long FirstShown, IReadOnlyList<Mp4Sample> Samples)
{
    /// <summary>How many channels the sound has, or 0 for pictures.</summary>
    public int ChannelCount { get; init; }

    /// <summary>The width of the pictures in pixels, or 0 for sound.</summary>
    public int Width { get; init; }

    /// <summary>The height of the pictures in pixels, or 0 for sound.</summary>
    public int Height { get; init; }

    /// <summary>How long it is shown or heard, in seconds.</summary>
    public double Seconds => (double)(Length - FirstShown) / UnitsPerSecond;
}
