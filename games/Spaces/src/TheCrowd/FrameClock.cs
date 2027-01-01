// 261231_code
// 261231_documentation
using System.Diagnostics;

namespace Shvlchck.Games.Spaces.TheCrowd;

/// <summary>Measures how long a part of the game takes, as the average of about a second.</summary>
/// <remarks>It looks at the clock of the computer, so its numbers are different each time. They are only shown, and no rule may use them.</remarks>
/// <param name="timesPerAverage">How many times make one average.</param>
internal sealed class FrameClock(int timesPerAverage)
{
    private long started;
    private TimeSpan total;
    private int times;

    /// <summary>The last average in thousandths of a second, or null before there is one.</summary>
    public double? Milliseconds { get; private set; }

    public void Begin()
    {
        started = Stopwatch.GetTimestamp();
    }

    public void End()
    {
        total += Stopwatch.GetElapsedTime(started);
        times++;

        if (times == timesPerAverage)
        {
            Milliseconds = total.TotalMilliseconds / times;
            (total, times) = (TimeSpan.Zero, 0);
        }
    }
}
