// 261228_code
// 261228_documentation
namespace Shvlchck.Effects;

/// <summary>Never lets the view flash more than three times in one second, however many effects a game starts at once.</summary>
internal sealed class FlashGuard
{
    /// <summary>How long ago the last flashes were, in seconds.</summary>
    private readonly float[] ages = [.. Enumerable.Repeat(float.PositiveInfinity, EffectChecker.MostFlashesPerSecond)];

    public void Step(float seconds)
    {
        for (int index = 0; index < ages.Length; index++)
        {
            ages[index] += seconds;
        }
    }

    /// <summary>Returns whether another flash may begin now, and remembers it.</summary>
    public bool TryBegin()
    {
        int oldest = Array.IndexOf(ages, ages.Max());

        if (ages[oldest] < 1f)
        {
            return false;
        }

        ages[oldest] = 0f;
        return true;
    }
}
