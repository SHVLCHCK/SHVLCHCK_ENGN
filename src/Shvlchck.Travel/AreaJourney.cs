// 261226_code
// 261226_documentation
namespace Shvlchck.Travel;

/// <summary>
/// The way from one area to another: the picture gets covered, the area changes while nobody sees it, and the picture comes back.
/// </summary>
/// <remarks>
/// Call <see cref="Step"/> in each step and let nothing else move meanwhile, so that nobody is hurt behind the cover. When
/// <see cref="IsTimeToChangeArea"/> is true, load the area in <see cref="Exit"/>. While drawing, put a rectangle of
/// <see cref="FadeSettings.Color"/> over the whole screen, as opaque as <see cref="Cover"/> says.<br/>
/// It only counts steps. The game loads the area, puts somebody into it and draws the cover.
/// </remarks>
public sealed class AreaJourney
{
    private readonly int stepsToCover;

    /// <summary>At least one, so that there is always a picture in which nobody can see the change.</summary>
    private readonly int stepsCovered;
    private readonly int stepsToUncover;
    private int steps;

    /// <summary>Begins to leave an area.</summary>
    /// <param name="exit">The exit, which says where the way leads.</param>
    /// <param name="fade">How long everything takes.</param>
    /// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
    public AreaJourney(AreaExit exit, FadeSettings fade, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(exit);
        ArgumentNullException.ThrowIfNull(fade);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        Exit = exit;
        stepsToCover = CountSteps(fade.SecondsToCover, stepsPerSecond);
        stepsCovered = Math.Max(1, CountSteps(fade.SecondsCovered, stepsPerSecond));
        stepsToUncover = CountSteps(fade.SecondsToUncover, stepsPerSecond);
    }

    /// <summary>Gets the exit, which says where the way leads.</summary>
    public AreaExit Exit { get; }

    /// <summary>Gets whether the area has to change now. This is so after exactly one step, while the picture is covered.</summary>
    public bool IsTimeToChangeArea => steps == stepsToCover + 1;

    /// <summary>Gets whether the next area is there and its picture is complete, so that the game goes on.</summary>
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

    /// <summary>Goes on by one step.</summary>
    public void Step()
    {
        steps++;
    }

    private static int CountSteps(float seconds, int stepsPerSecond)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }
}
