// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Digging;

/// <summary>How holes work that somebody digs during a fight. Use it as the type of a property in a data file.</summary>
internal sealed record HoleSettings
{
    [DataValue("The move that begins when somebody falls into a hole. Only an enemy with this move in its 'gameBegins' does.")]
    public required string Begins { get; init; }

    [DataValue("How far in front of whoever digs it the middle of a hole is, in tiles.", Minimum = 0, Maximum = 10)]
    public required float TilesInFront { get; init; }

    [DataValue("How wide a hole is, in tiles.", Minimum = 0.1, Maximum = 10)]
    public required float TilesWide { get; init; }

    [DataValue("How many holes there can be. One more closes the oldest one.", Minimum = 1, Maximum = 100)]
    public required int MostAtOnce { get; init; }

    [DataValue("How many a hole can hold. Everybody else runs over it.", Minimum = 1, Maximum = 100)]
    public required int MostHeld { get; init; }

    [DataValue("After how many seconds a hole closes when nobody fell into it. Otherwise it closes when the first one gets out.", Minimum = 0.1, Maximum = 3600)]
    public required float Seconds { get; init; }
}
