// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>The springs of a car, for data files. Their strength does not depend on the weight of the car.</summary>
public sealed record SpringSettings
{
    /// <summary>Gets the length of a spring that carries nothing.</summary>
    [DataValue("The length of a spring that carries nothing, from its upper end to the middle of the wheel.", Minimum = 0.05, Maximum = 5)]
    public required float Length { get; init; }

    /// <summary>Gets how often the car would swing up and down in one second.</summary>
    [DataValue("How often the car would swing up and down in one second. Less is softer, and more is harder.", Minimum = 0.2, Maximum = 10)]
    public required float SwingsPerSecond { get; init; }

    /// <summary>Gets how quickly the swinging stops.</summary>
    [DataValue("How quickly the swinging stops. 0 never stops, and with 1 it stops without going past its place.", Minimum = 0, Maximum = 2)]
    public required float Calming { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Length, 0.05f, 5f, nameof(Length));
        NumberCheck.ThrowIfOutside(SwingsPerSecond, 0.2f, 10f, nameof(SwingsPerSecond));
        NumberCheck.ThrowIfOutside(Calming, 0f, 2f, nameof(Calming));
    }
}
