// 261227_code
// 261227_documentation
namespace Shvlchck.Graphics;

/// <summary>A number that goes to a goal softly: it speeds up, slows down, and never swings past a goal that stands still.</summary>
/// <remarks>
/// Call <see cref="StepTo"/> in every step. The goal may be another one each time: the value then turns around softly, because it keeps
/// its speed. It moves like a weight on a spring with exactly as much friction as it needs to not swing. The movement between two steps
/// is calculated and not guessed, so any number of steps per second gives the same movement. It makes no garbage.
/// </remarks>
public sealed class SmoothedValue
{
    private readonly float stepSeconds;

    /// <summary>How strong the spring is. It is infinite when the value is always at its goal.</summary>
    private float stiffness;

    /// <summary>How much of the distance and the speed friction leaves after one step.</summary>
    private float partAfterStep;

    /// <summary>Makes a value that stands still at 0. Use <see cref="JumpTo"/> to let it begin somewhere else.</summary>
    /// <param name="secondsBehind">
    /// How far the value stays behind a goal that moves evenly, in seconds. With 0 it is always at the goal. A goal that stands still is
    /// almost reached after about three times as long.
    /// </param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0, or when there is not even one step.</exception>
    public SmoothedValue(float secondsBehind, int stepsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);
        stepSeconds = 1f / stepsPerSecond;
        SecondsBehind = secondsBehind;
    }

    /// <summary>Gets or sets how far the value stays behind a goal that moves evenly, in seconds.</summary>
    /// <remarks>It can change on the way, such as for a thing that hurries. The value keeps its speed then.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0.</exception>
    public float SecondsBehind
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SecondsBehind));

            // A game may set it in every step, and it is almost always the same number.
            if (field == value && partAfterStep != 0f)
            {
                return;
            }

            field = value;
            stiffness = 2f / value;
            partAfterStep = MathF.Exp(-stiffness * stepSeconds);
        }
    }

    /// <summary>Gets the number after the last step.</summary>
    public float Value { get; private set; }

    /// <summary>Gets how fast the number changes, in units each second. It is 0 for a value that is always at its goal.</summary>
    public float Speed { get; private set; }

    /// <summary>Goes one step nearer to a goal.</summary>
    /// <param name="goal">The goal, which can be another one in every step.</param>
    /// <exception cref="ArgumentException">Thrown when the goal is not an ordinary number.</exception>
    public void StepTo(float goal)
    {
        NumberCheck.ThrowIfNotFinite(goal, nameof(goal));

        if (float.IsInfinity(stiffness))
        {
            JumpTo(goal);
            return;
        }

        float distance = Value - goal;
        float push = (Speed + (stiffness * distance)) * stepSeconds;
        Value = goal + ((distance + push) * partAfterStep);
        Speed = (Speed - (stiffness * push)) * partAfterStep;
    }

    /// <summary>Puts the value somewhere at once, where it stands still.</summary>
    /// <param name="value">The new number.</param>
    /// <exception cref="ArgumentException">Thrown when it is not an ordinary number.</exception>
    public void JumpTo(float value)
    {
        NumberCheck.ThrowIfNotFinite(value, nameof(value));
        Value = value;
        Speed = 0f;
    }

    /// <summary>Moves the value into a range. It keeps its speed, so it goes on softly from there.</summary>
    internal void KeepBetween(float least, float most)
    {
        Value = Math.Clamp(Value, least, most);
    }
}
