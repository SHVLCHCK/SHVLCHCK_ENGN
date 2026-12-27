// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.DeepSett.Traveling;

/// <summary>How the picture disappears and comes back between two areas, for data files.</summary>
internal sealed record FadeSettings
{
    [DataValue("The color that covers the picture.")]
    public required Color Color { get; init; }

    [DataValue("How long it takes to cover the picture, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsToCover { get; init; }

    [DataValue("How long the picture stays covered, in seconds. The next area is made ready meanwhile.", Minimum = 0, Maximum = 5)]
    public required float SecondsCovered { get; init; }

    [DataValue("How long it takes until the next area shows, in seconds.", Minimum = 0, Maximum = 5)]
    public required float SecondsToUncover { get; init; }
}
