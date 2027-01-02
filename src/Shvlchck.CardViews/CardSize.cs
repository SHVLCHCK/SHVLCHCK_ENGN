// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardViews;

/// <summary>How large the cards are. It can be a part of a data file.</summary>
public sealed record CardSize
{
    /// <summary>Gets the width, in units of the world.</summary>
    [DataValue("The width of a card, in units of the world.", Minimum = 0.01, Maximum = 100)]
    public required float Width { get; init; }

    /// <summary>Gets the height of the printed side, in units.</summary>
    [DataValue("The height of the printed side, in units.", Minimum = 0.01, Maximum = 100)]
    public required float Height { get; init; }

    /// <summary>Gets how thick a card is, so how much higher a pile gets with each one, in units.</summary>
    [DataValue("How thick a card is, so how much higher a pile gets with each one, in units.", Minimum = 0.0001, Maximum = 10)]
    public required float Thickness { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Width, 0.01f, 100f, nameof(Width));
        NumberCheck.ThrowIfOutside(Height, 0.01f, 100f, nameof(Height));
        NumberCheck.ThrowIfOutside(Thickness, 0.0001f, 10f, nameof(Thickness));
    }
}
