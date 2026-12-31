// 261230_code
// 261230_documentation
namespace Shvlchck.Videos;

/// <summary>Says how far a video is. It runs evenly like a watch, and follows the speakers when they run a little faster or slower.</summary>
/// <remarks>
/// The speakers take their samples in lumps, so their own time jumps. Pictures that follow it directly would not move evenly.
/// </remarks>
/// <param name="time">The watch.</param>
internal sealed class PlaybackClock(TimeProvider time)
{
    /// <summary>A larger difference is no longer the lumps, for example after the speakers were changed.</summary>
    private const double LargestDifference = 0.1;

    /// <summary>Which part of the difference goes away each time.</summary>
    private const double Correction = 0.02;

    private double secondsBefore;
    private long startedAt;
    private bool isRunning;

    /// <summary>How far the video is, in seconds.</summary>
    public double Seconds => secondsBefore + (isRunning ? time.GetElapsedTime(startedAt).TotalSeconds : 0.0);

    /// <summary>Starts, or goes on after a pause. Calling it again does nothing.</summary>
    public void Run()
    {
        if (!isRunning)
        {
            startedAt = time.GetTimestamp();
            isRunning = true;
        }
    }

    /// <summary>Stops for a while. Calling it again does nothing.</summary>
    public void Pause()
    {
        secondsBefore = Seconds;
        isRunning = false;
    }

    /// <summary>Comes closer to the time of the speakers. Call it once for each picture on the display.</summary>
    /// <param name="soundSeconds">How much of the sound the speakers took.</param>
    public void Follow(double soundSeconds)
    {
        double difference = soundSeconds - Seconds;
        secondsBefore += Math.Abs(difference) > LargestDifference ? difference : difference * Correction;
    }
}
