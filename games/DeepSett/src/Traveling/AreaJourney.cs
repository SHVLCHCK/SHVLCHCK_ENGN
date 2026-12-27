// 261226_code
// 261226_documentation
namespace Shvlchck.Games.DeepSett.Traveling;

/// <summary>
/// The way from one area to another: the picture gets covered, the area changes while nobody sees it, and the picture comes back.
/// Nothing else should move meanwhile.
/// </summary>
/// <param name="exit">The exit, which says where the way leads.</param>
/// <param name="fade">How long everything takes.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
internal sealed class AreaJourney(AreaExit exit, FadeSettings fade, int stepsPerSecond)
{
    private readonly int stepsToCover = CountSteps(fade.SecondsToCover, stepsPerSecond);

    /// <summary>At least one, so that there is always a picture in which nobody can see the change.</summary>
    private readonly int stepsCovered = Math.Max(1, CountSteps(fade.SecondsCovered, stepsPerSecond));
    private readonly int stepsToUncover = CountSteps(fade.SecondsToUncover, stepsPerSecond);
    private int steps;

    public AreaExit Exit { get; } = exit;

    /// <summary>Gets whether the area has to change now. This is so in exactly one step.</summary>
    public bool IsAreaDue => steps == stepsToCover + 1;

    /// <summary>Gets whether the next area is there and its picture is complete.</summary>
    public bool IsOver => steps > stepsToCover + stepsCovered + stepsToUncover;

    /// <summary>Gets how much of the picture is covered, from 0 to 1.</summary>
    public float Cover
    {
        get
        {
            if (steps <= stepsToCover)
            {
                return stepsToCover == 0 ? 0f : (float)steps / stepsToCover;
            }

            int stepsOfUncovering = steps - stepsToCover - stepsCovered;

            if (stepsOfUncovering <= 0)
            {
                return 1f;
            }

            return IsOver ? 0f : 1f - ((float)stepsOfUncovering / (stepsToUncover + 1));
        }
    }

    public void Step()
    {
        steps++;
    }

    private static int CountSteps(float seconds, int stepsPerSecond)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }
}
