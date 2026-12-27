// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>How <see cref="GridPointer"/> moves while a key or a stick is held.</summary>
internal sealed record GridPointerSettings
{
    [DataValue("How long a direction is held until the chosen tile moves on by itself, in seconds.", Minimum = 0.02, Maximum = 5)]
    public required float SecondsBeforeRepeat { get; init; }

    [DataValue("How long each tile takes after that, in seconds.", Minimum = 0.02, Maximum = 5)]
    public required float SecondsBetweenRepeats { get; init; }
}
