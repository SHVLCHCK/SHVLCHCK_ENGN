// 261228_code
// 261228_documentation
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>Makes a picture slowly brighter in the dark and darker in bright light, as eyes do. Give it to <see cref="BrightLight.Eyes"/>.</summary>
/// <remarks>
/// The graphics card measures how bright the finished world is, so the game does not have to know. Keep one of these for each view, and call
/// <see cref="Step"/> in every step. The first picture is adapted at once.<br/>
/// It changes only what is seen, so a game stays the same for the same input.
/// </remarks>
public sealed class EyeAdaptation
{
    private readonly float stepSeconds;
    private float secondsSinceDrawn;
    private bool adaptsAtOnce = true;

    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is not even one step.</exception>
    public EyeAdaptation(int stepsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);
        stepSeconds = 1f / stepsPerSecond;
    }

    /// <summary>Gets or sets how much of the difference the eyes take away. With 1, a night looks as bright as a day in the end.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not a number from 0 to 1.</exception>
    public float Strength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Strength));
            field = value;
        }
    } = 0.6f;

    /// <summary>Gets or sets how long it takes until the eyes see well in the dark, in seconds.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not an ordinary number of at least 0.</exception>
    public float SecondsToDark
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SecondsToDark));
            field = value;
        }
    } = 3f;

    /// <summary>Gets or sets how long it takes until bright light does not dazzle anymore, in seconds. Real eyes are faster at this.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not an ordinary number of at least 0.</exception>
    public float SecondsToBright
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SecondsToBright));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how many times brighter a dark picture can get.</summary>
    /// <exception cref="ArgumentException">Thrown when it is not a number from 1 to 1000.</exception>
    public float MostBrighter
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, 1f, BrightLight.MostBrightness, nameof(MostBrighter));
            field = value;
        }
    } = 8f;

    /// <summary>Gets or sets how many times darker a bright picture can get.</summary>
    /// <exception cref="ArgumentException">Thrown when it is not a number from 1 to 1000.</exception>
    public float MostDarker
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, 1f, BrightLight.MostBrightness, nameof(MostDarker));
            field = value;
        }
    } = 8f;

    /// <summary>What the eyes are used to, on the graphics card, or null before the first picture.</summary>
    internal EyeMemory? Memory { get; set; }

    /// <summary>Lets the time of one step go by.</summary>
    public void Step()
    {
        secondsSinceDrawn += stepSeconds;
    }

    /// <summary>Lets the next picture be adapted at once, such as after the game jumped to another place.</summary>
    public void AdaptAtOnce()
    {
        adaptsAtOnce = true;
    }

    /// <summary>Gives how much time went by since the last picture, and starts to count again. It is infinite when the eyes adapt at once.</summary>
    internal float TakeSeconds()
    {
        float seconds = adaptsAtOnce ? float.PositiveInfinity : secondsSinceDrawn;
        secondsSinceDrawn = 0f;
        adaptsAtOnce = false;
        return seconds;
    }
}
