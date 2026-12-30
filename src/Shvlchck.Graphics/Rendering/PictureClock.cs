// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>Says when something that moves in few pictures, as if somebody had drawn each of them, shows the next one.</summary>
internal struct PictureClock
{
    private double seconds;

    /// <summary>Lets time go by. Gives true when the next picture has to be shown.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <param name="picturesPerSecond">How many pictures there are in one second, or 0 for a new one in every step.</param>
    public bool Step(float stepSeconds, float picturesPerSecond)
    {
        if (picturesPerSecond <= 0f)
        {
            return true;
        }

        double before = Math.Floor(seconds * picturesPerSecond);
        seconds += stepSeconds;
        return Math.Floor(seconds * picturesPerSecond) > before;
    }
}
