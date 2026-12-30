// 261228_code
// 261228_documentation
namespace Shvlchck.Engine;

/// <summary>A vibration that a game asked for while it ran without a window. <see cref="HeadlessGame{TGame}.PlayedVibrations"/> lists them.</summary>
/// <param name="Step">
/// The step in which it started, where 1 is the first one. 0 means that it was asked for while the game was loading.
/// </param>
/// <param name="Slow">How strongly the slow motor was asked to run, from 0 to 1. The player's setting is not in it.</param>
/// <param name="Quick">The same for the quick motor.</param>
/// <param name="Seconds">For how long it was asked for.</param>
public sealed record PlayedVibration(long Step, float Slow, float Quick, float Seconds)
{
    /// <summary>Gets the step in which the game stopped all vibration while this one still went on, or null when it did not.</summary>
    public long? StoppedStep { get; init; }
}
