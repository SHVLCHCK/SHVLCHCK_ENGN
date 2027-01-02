// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Composing.Writing;

/// <summary>
/// Random numbers that always follow from a seed and a name, so that each part of a song has numbers of its own. When one part
/// needs more of them than before, the others stay as they were.
/// </summary>
/// <remarks>
/// It uses the published PCG32 method, and FNV-1a for the name. Every song that was ever composed depends on these numbers, so
/// they must never change. <see cref="Core.RandomNumbers"/> gives other ones.
/// </remarks>
internal sealed class RandomStream
{
    private const ulong Multiplier = 6364136223846793005;
    private const ulong FirstHash = 14695981039346656037;
    private const ulong HashPrime = 1099511628211;

    private readonly ulong increment;
    private ulong state;

    public RandomStream(ulong seed, string name)
    {
        ulong hash = FirstHash;

        foreach (char letter in name)
        {
            hash = (hash ^ letter) * HashPrime;
        }

        // The method needs an odd number here.
        increment = (hash << 1) | 1;
        NextBits();
        state += seed;
        NextBits();
    }

    /// <summary>Gives a whole number from 0 up to but not including <paramref name="count"/>.</summary>
    public int Next(int count)
    {
        return (int)(((ulong)NextBits() * (uint)count) >> 32);
    }

    /// <param name="percent">How likely a yes is, from 0 to 100.</param>
    public bool NextBool(int percent)
    {
        return Next(100) < percent;
    }

    public T Pick<T>(IReadOnlyList<T> items)
    {
        return items[Next(items.Count)];
    }

    private uint NextBits()
    {
        ulong old = state;
        state = (old * Multiplier) + increment;
        uint mixed = (uint)(((old >> 18) ^ old) >> 27);
        return BitOperations.RotateRight(mixed, (int)(old >> 59));
    }
}
