// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>How the triangle looks that says that the button leads on, for data files.</summary>
public sealed record GoOnSignStyle
{
    /// <summary>Gets its width. It is half as high.</summary>
    [DataValue("Its width. It is half as high.", Minimum = 1, Maximum = 1000)]
    public required float Width { get; init; }

    /// <summary>Gets its color.</summary>
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Gets how long it shows and then does not show, in seconds each.</summary>
    [DataValue("How long it shows and then does not show, in seconds each.", Minimum = 0.02, Maximum = 10)]
    public required float SecondsOfBlink { get; init; }
}
