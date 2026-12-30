// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The colors of the picture of a sound.</summary>
internal sealed record TonesEntry
{
    [DataValue("What is behind the tones.")]
    public required Color Background { get; init; }

    [DataValue("A tone that is hardly there.")]
    public required Color Soft { get; init; }

    [DataValue("A tone that is well heard.")]
    public required Color Clear { get; init; }

    [DataValue("One of the strongest tones.")]
    public required Color Strong { get; init; }

    [DataValue("The bars that say how loud all of it is.")]
    public required Color Loudness { get; init; }

    [DataValue("The lines at the tones of 100, 1000 and 10000 hertz.")]
    public required Color Lines { get; init; }

    [DataValue("The words at these lines.")]
    public required Color Words { get; init; }
}
