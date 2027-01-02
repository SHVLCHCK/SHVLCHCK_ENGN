// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.CardMatches;

/// <summary>Any number of different keywords. It is a plain value, so copying it makes no garbage.</summary>
public readonly record struct KeywordSet
{
    private readonly uint bits;

    /// <summary>Puts keywords together.</summary>
    /// <param name="keywords">The keywords. One that is there twice counts once.</param>
    public KeywordSet(params ReadOnlySpan<CardKeyword> keywords)
    {
        foreach (CardKeyword keyword in keywords)
        {
            bits |= GetBit(keyword);
        }
    }

    private KeywordSet(uint bits)
    {
        this.bits = bits;
    }

    /// <summary>Gets how many there are.</summary>
    public int Count => BitOperations.PopCount(bits);

    /// <summary>Says whether a keyword is among them.</summary>
    /// <param name="keyword">The keyword.</param>
    public bool Contains(CardKeyword keyword)
    {
        return (bits & GetBit(keyword)) != 0;
    }

    /// <summary>Puts two of these together.</summary>
    /// <param name="other">The other keywords.</param>
    /// <returns>Everything that is in one of them or in both.</returns>
    public KeywordSet Add(KeywordSet other)
    {
        return new KeywordSet(bits | other.bits);
    }

    /// <summary>Lists them, always in the same order.</summary>
    /// <returns>The keywords.</returns>
    public IReadOnlyList<CardKeyword> ToList()
    {
        KeywordSet all = this;
        return [.. Enum.GetValues<CardKeyword>().Where(keyword => all.Contains(keyword))];
    }

    /// <summary>Writes the keywords down, for messages and tests.</summary>
    /// <returns>Their names with commas.</returns>
    public override string ToString()
    {
        return string.Join(", ", ToList());
    }

    private static uint GetBit(CardKeyword keyword)
    {
        return 1u << (int)keyword;
    }
}
