// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.CallASpade.Dragging;

/// <summary>How dragging feels.</summary>
internal sealed record DragSettings
{
    [DataValue(
        "How far the mouse can move with the button down and still only click, as a share of the height of the picture.",
        Minimum = 0,
        Maximum = 0.2)]
    public required float ClickDistance { get; init; }
}
