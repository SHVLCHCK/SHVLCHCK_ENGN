// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardViews;

/// <summary>How the cards of a <see cref="CardGrid"/> lie. It can be a part of a data file.</summary>
public sealed record CardGridSettings
{
    /// <summary>Gets how large the cards are at least, compared with their usual size.</summary>
    [DataValue("How large the cards are at least. 1 is their usual size. They grow a little until their columns fill the whole width.", Minimum = 0.01, Maximum = 100)]
    public required float Scale { get; init; }

    /// <summary>Gets how far apart the middles of two cards beside each other are at least, in units.</summary>
    [DataValue("How far apart the middles of two cards beside each other are at least, in units.", Minimum = 0.01, Maximum = 1000)]
    public required float ColumnWidth { get; init; }

    /// <summary>Gets how far apart the middles of two cards below each other are at least, in units.</summary>
    [DataValue("How far apart the middles of two cards below each other are at least, in units.", Minimum = 0.01, Maximum = 1000)]
    public required float RowHeight { get; init; }

    /// <summary>Gets how many columns there are at most, or null for as many as fit. 1 makes a list.</summary>
    [DataValue("How many columns there are at most. 1 makes a list. Left out, there are as many as fit.", Minimum = 1, Maximum = 1000)]
    public int? MostColumns { get; init; }

    /// <summary>Gets how far the cards stay behind while they are scrolled, in seconds.</summary>
    [DataValue("How far the cards stay behind while they are scrolled, in seconds. They are there after about three times as long.", Minimum = 0, Maximum = 5)]
    public required float SecondsBehind { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Scale, 0.01f, 100f, nameof(Scale));
        NumberCheck.ThrowIfOutside(ColumnWidth, 0.01f, 1000f, nameof(ColumnWidth));
        NumberCheck.ThrowIfOutside(RowHeight, 0.01f, 1000f, nameof(RowHeight));
        NumberCheck.ThrowIfOutside(MostColumns ?? 1, 1f, 1000f, nameof(MostColumns));
        NumberCheck.ThrowIfOutside(SecondsBehind, 0f, 5f, nameof(SecondsBehind));
    }
}
