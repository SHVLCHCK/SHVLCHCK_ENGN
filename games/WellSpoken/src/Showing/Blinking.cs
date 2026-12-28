// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>Lets somebody blink at uneven times, and sometimes twice.</summary>
internal sealed class Blinking(BlinkingNumbers numbers, RandomNumbers random, int stepsPerSecond)
{
    private readonly UnevenTimer timer = new(random, numbers.LeastSecondsBetween, numbers.MostSecondsBetween, stepsPerSecond);

    /// <summary>How long the blink has been going on, or null when there is none.</summary>
    private float? seconds;

    private bool isAgain;

    /// <summary>How far the lids are down because of the blink, from 0 to 1.</summary>
    public float Closedness { get; private set; }

    public void Step()
    {
        if (timer.Step() && seconds is null)
        {
            seconds = 0f;
            isAgain = random.NextBool(numbers.ChanceOfTwo);
        }

        if (seconds is not float passed)
        {
            Closedness = 0f;
            return;
        }

        passed += 1f / stepsPerSecond;
        Closedness = FindClosedness(passed);
        seconds = passed;

        if (passed >= numbers.SecondsToClose + numbers.SecondsClosed + numbers.SecondsToOpen)
        {
            seconds = isAgain ? 0f : null;
            isAgain = false;
        }
    }

    private float FindClosedness(float passed)
    {
        if (passed < numbers.SecondsToClose)
        {
            return passed / numbers.SecondsToClose;
        }

        float open = passed - numbers.SecondsToClose - numbers.SecondsClosed;
        return open < 0f ? 1f : MathF.Max(0f, 1f - (open / numbers.SecondsToOpen));
    }
}
