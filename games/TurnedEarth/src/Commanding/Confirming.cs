// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.TurnedEarth.Commanding;

/// <summary>What the player has to confirm with a second press.</summary>
internal sealed record Confirming
{
    [DataValue("True when going somewhere needs a second press. It can also be taken back, so false saves a press.")]
    public required bool Going { get; init; }

    [DataValue("True when a blow needs a second press. It cannot be taken back.")]
    public required bool Striking { get; init; }

    [DataValue("True when ending a turn needs a second press while somebody could still do something.")]
    public required bool EndOfTurn { get; init; }
}
