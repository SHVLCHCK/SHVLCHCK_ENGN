// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>The part of a car that its wheels carry, for data files.</summary>
public sealed record ChassisSettings
{
    /// <summary>Gets the weight of the car in kilograms. It changes only how cars push each other.</summary>
    [DataValue("The weight of the car in kilograms. The other values are made so that it changes only how cars push each other.", Minimum = 1, Maximum = 100000)]
    public required float Mass { get; init; }

    /// <summary>Gets the width of the car's weight.</summary>
    [DataValue("The width of the car's weight. A wider and longer weight is slower to turn.", Minimum = 0.1, Maximum = 20)]
    public required float Width { get; init; }

    /// <summary>Gets the height of the car's weight.</summary>
    [DataValue("The height of the car's weight.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    /// <summary>Gets the length of the car's weight.</summary>
    [DataValue("The length of the car's weight. More makes the car calmer in corners.", Minimum = 0.1, Maximum = 20)]
    public required float Length { get; init; }

    /// <summary>Gets how strongly the car rubs along walls and the ground.</summary>
    [DataValue("How strongly the car rubs along walls and the ground. 0 slides along them freely, and 1 rubs as much as they say.", Minimum = 0, Maximum = 10)]
    public required float Roughness { get; init; }

    /// <summary>Gets how much the car bounces off walls.</summary>
    [DataValue("How much the car bounces off walls. 0 does not bounce, and 1 bounces as much as they say.", Minimum = 0, Maximum = 1)]
    public required float Springiness { get; init; }

    /// <summary>Gets the speed that the car never exceeds, in meters per second.</summary>
    [DataValue("The car never gets faster than this, in meters per second, whatever happens.", Minimum = 1, Maximum = 1000)]
    public required float HighestSpeed { get; init; }

    /// <summary>Gets the balls that touch walls and the ground.</summary>
    [DataValue("The balls that touch walls and the ground. A thing that is thinner than the space between two of them can get in there.")]
    public required IReadOnlyList<ChassisBall> Balls { get; init; }

    /// <summary>Gets the bars that touch other cars. Without any, cars touch each other with their balls.</summary>
    [DataValue(
        "The bars that touch other cars. A bar is a ball that was pulled along a line, so two cars slide along each other without "
            + "catching. Without any, cars touch each other with their balls.")]
    public required IReadOnlyList<ChassisBar> Bars { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Mass, 1f, 100000f, nameof(Mass));
        NumberCheck.ThrowIfOutside(Width, 0.1f, 20f, nameof(Width));
        NumberCheck.ThrowIfOutside(Height, 0.1f, 20f, nameof(Height));
        NumberCheck.ThrowIfOutside(Length, 0.1f, 20f, nameof(Length));
        NumberCheck.ThrowIfOutside(Roughness, 0f, 10f, nameof(Roughness));
        NumberCheck.ThrowIfOutside(Springiness, 0f, 1f, nameof(Springiness));
        NumberCheck.ThrowIfOutside(HighestSpeed, 1f, 1000f, nameof(HighestSpeed));

        foreach (ChassisBall ball in Balls)
        {
            ball.ThrowIfWrong();
        }

        foreach (ChassisBar bar in Bars)
        {
            bar.ThrowIfWrong();
        }
    }
}
