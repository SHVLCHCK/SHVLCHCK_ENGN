// 261228_code
// 261228_documentation
using Shvlchck.Graphics;

namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>A number that follows its goal softly, with the one before the step, so that a picture between two steps can show it too.</summary>
internal sealed class ShownValue(float secondsBehind, int stepsPerSecond)
{
    private readonly SmoothedValue value = new(secondsBehind, stepsPerSecond);
    private float before;

    public float Value => value.Value;

    /// <summary>How fast the number changes, in units each second.</summary>
    public float Speed => value.Speed;

    public void StepTo(float goal)
    {
        before = value.Value;
        value.StepTo(goal);
    }

    public void JumpTo(float goal)
    {
        value.JumpTo(goal);
        before = goal;
    }

    /// <summary>Follows softly, or is there at once.</summary>
    public void MoveTo(float goal, bool isAtOnce)
    {
        if (isAtOnce)
        {
            JumpTo(goal);
        }
        else
        {
            StepTo(goal);
        }
    }

    /// <summary>Gives the number for a picture.</summary>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1.</param>
    public float Get(float blend)
    {
        return float.Lerp(before, value.Value, blend);
    }
}
