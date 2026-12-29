// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>Makes the gamepad vibrate. A game gets it as <c>devices.Vibration</c> and asks it for each thing that should be felt.</summary>
/// <remarks>
/// A gamepad has a slow motor, which is felt as a heavy shudder, and a quick motor, which is felt as a fine buzz. A request counts in
/// the steps of the game and stops by itself. Several at once do not add up: each motor runs as strongly as the strongest request.<br/>
/// The engine stops everything when the window is minimized or loses the focus, and when the game ends. It does not know when a game
/// pauses, so call <see cref="Stop"/> then.<br/>
/// Nothing is felt without a gamepad, with one that cannot vibrate, in a run without a window or while a recording plays. A game
/// does not have to care.
/// </remarks>
public sealed class GamepadVibration
{
    private readonly List<Request> requests = new(16);

    /// <summary>Gets or sets how strongly the player wants to feel it, from 0 for not at all to 1 for as the game asks.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float PlayerStrength
    {
        get;

        set
        {
            // This is false also for something that is not a number.
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "PlayerStrength must be a number from 0 to 1.");
            }

            field = value;
        }
    } = 1f;

    /// <summary>Gets whether a request goes on.</summary>
    public bool IsVibrating => requests.Count > 0;

    /// <summary>Told of each request, so that a run without a window can list them.</summary>
    internal Action<float, float, float>? Asked { get; set; }

    /// <summary>Told when requests are ended before their time.</summary>
    internal Action? Stopped { get; set; }

    /// <summary>Asks the gamepad to vibrate from this step on.</summary>
    /// <param name="slow">How strongly the slow motor runs, from 0 to 1. More than 1 counts as 1.</param>
    /// <param name="quick">How strongly the quick motor runs, from 0 to 1. More than 1 counts as 1.</param>
    /// <param name="seconds">For how long. It is at least one step. A motor needs about 0.05 seconds to be felt.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when a value is below 0 or not an ordinary number.
    /// </exception>
    public void Vibrate(float slow, float quick, float seconds)
    {
        ThrowIfBelowZero(slow, nameof(slow));
        ThrowIfBelowZero(quick, nameof(quick));
        ThrowIfBelowZero(seconds, nameof(seconds));
        Request request = new(MathF.Min(slow, 1f), MathF.Min(quick, 1f), seconds);

        if (seconds == 0f || (request.Slow == 0f && request.Quick == 0f))
        {
            return;
        }

        Asked?.Invoke(request.Slow, request.Quick, seconds);

        // What another request does anyway need not be kept, so the list stays short.
        for (int index = requests.Count - 1; index >= 0; index--)
        {
            if (requests[index].Covers(request))
            {
                return;
            }

            if (request.Covers(requests[index]))
            {
                requests.RemoveAt(index);
            }
        }

        requests.Add(request);
    }

    /// <summary>Ends all vibration at once, such as when the game pauses.</summary>
    public void Stop()
    {
        if (requests.Count == 0)
        {
            return;
        }

        requests.Clear();
        Stopped?.Invoke();
    }

    /// <summary>Gives how strongly the motors run in this step, and goes on to the next one. The engine calls it after each step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    internal (float Slow, float Quick) EndStep(float stepSeconds)
    {
        // Half a step is left out or added, so that a request has always the same number of steps.
        float over = stepSeconds / 2f;
        float slow = 0f;
        float quick = 0f;

        for (int index = requests.Count - 1; index >= 0; index--)
        {
            Request request = requests[index];
            slow = MathF.Max(slow, request.Slow);
            quick = MathF.Max(quick, request.Quick);
            float left = request.SecondsLeft - stepSeconds;

            if (left <= over)
            {
                requests.RemoveAt(index);
            }
            else
            {
                requests[index] = request with { SecondsLeft = left };
            }
        }

        return (slow * PlayerStrength, quick * PlayerStrength);
    }

    private static void ThrowIfBelowZero(float value, string name)
    {
        if (!float.IsFinite(value) || value < 0f)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be an ordinary number of at least 0.");
        }
    }

    private readonly record struct Request(float Slow, float Quick, float SecondsLeft)
    {
        public bool Covers(in Request other)
        {
            return Slow >= other.Slow && Quick >= other.Quick && SecondsLeft >= other.SecondsLeft;
        }
    }
}
