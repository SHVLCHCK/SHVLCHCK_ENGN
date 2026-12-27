// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>What a driver does with a car, whether a person or the computer.</summary>
/// <param name="Throttle">How far the throttle is down, from 0 to 1.</param>
/// <param name="Brake">How far the brake is down, from 0 to 1. A car that stands still drives backward with it.</param>
/// <param name="Steering">Where the steering wheel is, from -1 for the left to 1 for the right.</param>
internal readonly record struct CarControls(float Throttle, float Brake, float Steering);
