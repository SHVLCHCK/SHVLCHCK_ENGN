// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>Says when it is time for something that happens again and again, but never evenly.</summary>
internal sealed class UnevenTimer
{
    private readonly RandomNumbers random;
    private readonly float leastSeconds;
    private readonly float mostSeconds;
    private readonly int stepsPerSecond;
    private int stepsLeft;

    public UnevenTimer(RandomNumbers random, float leastSeconds, float mostSeconds, int stepsPerSecond)
    {
        this.random = random;
        this.leastSeconds = leastSeconds;
        this.mostSeconds = mostSeconds;
        this.stepsPerSecond = stepsPerSecond;

        // The first time can come at any moment, so that people who come in together do not blink together.
        stepsLeft = CountSteps(random.NextFloat(0f, mostSeconds));
    }

    /// <summary>Counts one step, and says whether it is time.</summary>
    public bool Step()
    {
        stepsLeft--;

        if (stepsLeft > 0)
        {
            return false;
        }

        // Whoever writes the data may mix up the two numbers.
        stepsLeft = CountSteps(random.NextFloat(MathF.Min(leastSeconds, mostSeconds), MathF.Max(leastSeconds, mostSeconds)));
        return true;
    }

    private int CountSteps(float seconds)
    {
        return Math.Max(1, (int)MathF.Round(seconds * stepsPerSecond));
    }
}
