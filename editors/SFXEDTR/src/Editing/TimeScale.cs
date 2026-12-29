// 261229_code
// 261229_documentation
namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Says where a moment is on the timeline.</summary>
/// <param name="Left">Where the effect begins, in pixels.</param>
/// <param name="Width">How wide the whole time is, in pixels.</param>
/// <param name="Length">How long the whole time is, in seconds.</param>
internal readonly record struct TimeScale(float Left, float Width, float Length)
{
    private static readonly float[] Steps = [0.05f, 0.1f, 0.2f, 0.5f, 1f, 2f, 5f, 10f, 20f, 50f, 100f, 200f];

    public float FindPlace(float seconds)
    {
        return Left + (seconds / Length * Width);
    }

    /// <summary>Gives the moment at a place, which can also be beside the timeline.</summary>
    public float FindSeconds(float place)
    {
        return Width > 0f ? (place - Left) / Width * Length : 0f;
    }

    /// <summary>Finds how many seconds are between two numbers, so that they do not touch each other.</summary>
    /// <param name="leastDistance">The least distance in pixels.</param>
    public float FindStep(float leastDistance)
    {
        foreach (float step in Steps)
        {
            if (step / Length * Width >= leastDistance)
            {
                return step;
            }
        }

        return Steps[^1];
    }
}
