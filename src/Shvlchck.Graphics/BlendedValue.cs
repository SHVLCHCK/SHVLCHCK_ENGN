// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics;

/// <summary>
/// A number that follows its goal softly, like a <see cref="SmoothedValue"/>, and also knows where it was before the last step. So a picture
/// that is drawn between two steps can show it without trembling.
/// </summary>
/// <remarks>Call <see cref="StepTo"/> in every step, and <see cref="Get"/> with <c>frame.Blend</c> while drawing. It makes no garbage.</remarks>
/// <param name="secondsBehind">How far it stays behind a goal that moves evenly, in seconds. With 0 it is always at the goal.</param>
/// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
/// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0, or when there is not even one step.</exception>
public sealed class BlendedValue(float secondsBehind, int stepsPerSecond)
{
    private readonly SmoothedValue value = new(secondsBehind, stepsPerSecond);
    private float before;

    /// <summary>Gets the number after the last step.</summary>
    public float Value => value.Value;

    /// <summary>Gets how fast the number changes, in units each second.</summary>
    public float Speed => value.Speed;

    /// <summary>Goes one step nearer to a goal.</summary>
    /// <param name="goal">The goal, which can be another one in every step.</param>
    /// <exception cref="ArgumentException">Thrown when the goal is not an ordinary number.</exception>
    public void StepTo(float goal)
    {
        before = value.Value;
        value.StepTo(goal);
    }

    /// <summary>Puts the number somewhere at once, where it stands still.</summary>
    /// <param name="number">The new number.</param>
    /// <exception cref="ArgumentException">Thrown when it is not an ordinary number.</exception>
    public void JumpTo(float number)
    {
        value.JumpTo(number);
        before = number;
    }

    /// <summary>Goes one step nearer to a goal, or is there at once.</summary>
    /// <param name="goal">The goal.</param>
    /// <param name="isAtOnce">True to be there at once, such as after the game jumped to another place.</param>
    /// <exception cref="ArgumentException">Thrown when the goal is not an ordinary number.</exception>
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

    /// <summary>Gets the number for a picture between two steps.</summary>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1. While drawing it is <c>frame.Blend</c>.</param>
    /// <returns>The number at that moment.</returns>
    public float Get(float blend)
    {
        return float.Lerp(before, value.Value, blend);
    }
}
