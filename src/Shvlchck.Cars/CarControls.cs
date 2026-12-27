// 261227_code
// 261227_documentation
namespace Shvlchck.Cars;

/// <summary>What a driver does with a car, whether a person or the computer.</summary>
/// <param name="Throttle">How far the throttle is down, from 0 to 1. While the car rolls backward, it brakes.</param>
/// <param name="Brake">How far the brake is down, from 0 to 1. A car that stands still drives backward with it.</param>
/// <param name="Steering">Where the steering wheel is, from -1 for the left to 1 for the right.</param>
public readonly record struct CarControls(float Throttle, float Brake, float Steering)
{
    /// <summary>A number that is no number would spread to everything that the car touches.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Throttle, 0f, 1f, nameof(Throttle));
        NumberCheck.ThrowIfOutside(Brake, 0f, 1f, nameof(Brake));
        NumberCheck.ThrowIfOutside(Steering, -1f, 1f, nameof(Steering));
    }
}
