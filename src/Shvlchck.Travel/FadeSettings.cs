// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Travel;

/// <summary>How the picture disappears and comes back between two areas, for data files.</summary>
public sealed record FadeSettings
{
    /// <summary>Gets the color that covers the picture.</summary>
    [DataValue("The color that covers the picture.")]
    public required Color Color { get; init; }

    /// <summary>Gets how long it takes to cover the picture, in seconds.</summary>
    [DataValue("How long it takes to cover the picture, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsToCover { get; init; }

    /// <summary>Gets how long the picture stays covered, in seconds.</summary>
    [DataValue("How long the picture stays covered, in seconds. The next area is made ready meanwhile.", Minimum = 0, Maximum = 5)]
    public required float SecondsCovered { get; init; }

    /// <summary>Gets how long it takes until the next area shows, in seconds.</summary>
    [DataValue("How long it takes until the next area shows, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsToUncover { get; init; }
}
