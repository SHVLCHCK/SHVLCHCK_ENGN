// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Grids;

/// <summary>How <see cref="GridPointer"/> moves while a key or a stick is held. It can be a part of a data file.</summary>
public sealed record GridPointerSettings
{
    /// <summary>Gets how long a direction is held until the chosen tile moves on by itself, in seconds.</summary>
    [DataValue("How long a direction is held until the chosen tile moves on by itself, in seconds.", Minimum = 0.02, Maximum = 5)]
    public required float SecondsBeforeRepeat { get; init; }

    /// <summary>Gets how long each tile takes after that, in seconds.</summary>
    [DataValue("How long each tile takes after that, in seconds.", Minimum = 0.02, Maximum = 5)]
    public required float SecondsBetweenRepeats { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(SecondsBeforeRepeat, 0.02f, 5f, nameof(SecondsBeforeRepeat));
        NumberCheck.ThrowIfOutside(SecondsBetweenRepeats, 0.02f, 5f, nameof(SecondsBetweenRepeats));
    }
}
