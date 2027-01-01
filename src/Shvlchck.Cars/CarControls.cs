// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>What a driver does with a car, whether a person or the computer.</summary>
/// <param name="Throttle">How far the throttle is down, from 0 to 1. While the car rolls backward, it brakes.</param>
/// <param name="Brake">How far the brake is down, from 0 to 1. A car that stands still drives backward with it.</param>
/// <param name="Steering">Where the steering wheel is, from -1 for the left to 1 for the right.</param>
public readonly record struct CarControls(float Throttle, float Brake, float Steering)
{
    /// <summary>Reads what the player does with a car, from keys, buttons or a stick.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="throttle">The name of the action in <c>input.json</c> that drives forward.</param>
    /// <param name="brake">The same for braking and driving backward.</param>
    /// <param name="left">The same for steering to the left.</param>
    /// <param name="right">The same for steering to the right.</param>
    /// <returns>What the driver does.</returns>
    /// <exception cref="ShvlchckException">Thrown when there is no action with one of the names.</exception>
    public static CarControls Read(InputState input, string throttle, string brake, string left, string right)
    {
        ArgumentNullException.ThrowIfNull(input);
        return new CarControls(input.GetStrength(throttle), input.GetStrength(brake), input.GetStrength(right) - input.GetStrength(left));
    }

    /// <summary>A number that is no number would spread to everything that the car touches.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Throttle, 0f, 1f, nameof(Throttle));
        NumberCheck.ThrowIfOutside(Brake, 0f, 1f, nameof(Brake));
        NumberCheck.ThrowIfOutside(Steering, -1f, 1f, nameof(Steering));
    }
}
