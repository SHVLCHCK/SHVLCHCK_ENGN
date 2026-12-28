// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Dragging;

/// <summary>How <see cref="DragAndDrop{TThing, TPlace}"/> feels. It can be a part of a data file.</summary>
public sealed record DragSettings
{
    private const float MostClickDistance = 0.2f;

    /// <summary>Gets how far the mouse can move with its button down and still only click, as a share of the height of the picture.</summary>
    [DataValue(
        "How far the mouse can move with the button down and still only click, as a share of the height of the picture.",
        Minimum = 0,
        Maximum = 0.2)]
    public required float ClickDistance { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        // This is true also for something that is not a number.
        if (!(ClickDistance >= 0f && ClickDistance <= MostClickDistance))
        {
            throw new ArgumentException(
                FormattableString.Invariant($"{nameof(ClickDistance)} is {ClickDistance}, but it must be from 0 to {MostClickDistance}."),
                nameof(ClickDistance));
        }
    }
}
