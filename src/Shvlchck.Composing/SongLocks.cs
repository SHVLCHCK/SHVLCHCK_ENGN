// 261230_code
// 261230_documentation
using Shvlchck.Music;

namespace Shvlchck.Composing;

/// <summary>What a new variation of a song must not change: whole parts, and single bars of the sections.</summary>
/// <param name="Parts">One bit for each part, in the order of <see cref="SongLayer"/>.</param>
/// <param name="Bars">Ten bits for each section, in the order of <see cref="SongSection"/>.</param>
internal readonly record struct SongLocks(int Parts = 0, ulong Bars = 0)
{
    /// <summary>Only the first bars of a section can be locked. No section that was composed has more than eight.</summary>
    public const int BarsPerSection = 10;

    public bool HasPart(SongLayer part)
    {
        return (Parts & GetBit(part)) != 0;
    }

    /// <param name="section">The section.</param>
    /// <param name="bar">The bar, starting at 0.</param>
    public bool HasBar(SongSection section, int bar)
    {
        return CanLock(bar) && (Bars & GetBit(section, bar)) != 0;
    }

    /// <summary>Locks a part, or unlocks it when it is locked.</summary>
    public SongLocks Toggle(SongLayer part)
    {
        return this with { Parts = Parts ^ GetBit(part) };
    }

    /// <summary>Locks a bar, or unlocks it when it is locked. A bar that cannot be locked changes nothing.</summary>
    /// <param name="section">The section.</param>
    /// <param name="bar">The bar, starting at 0.</param>
    public SongLocks Toggle(SongSection section, int bar)
    {
        return CanLock(bar) ? this with { Bars = Bars ^ GetBit(section, bar) } : this;
    }

    private static bool CanLock(int bar)
    {
        return bar is >= 0 and < BarsPerSection;
    }

    private static int GetBit(SongLayer part)
    {
        return 1 << (int)part;
    }

    private static ulong GetBit(SongSection section, int bar)
    {
        return 1UL << (((int)section * BarsPerSection) + bar);
    }
}
