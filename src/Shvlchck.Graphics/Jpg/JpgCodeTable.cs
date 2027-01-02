// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics.Jpg;

/// <summary>A table of Huffman codes: short codes for values that are common, and long ones for the others.</summary>
internal sealed class JpgCodeTable
{
    /// <summary>The longest code.</summary>
    public const int LongestCode = 16;

    /// <summary>Codes up to this length are found with one look. Nearly all are that short.</summary>
    private const int QuickLength = 9;

    private readonly byte[] values;

    /// <summary>For each possible beginning: the length of its code in the upper byte and its value in the lower one, or 0 for a longer code.</summary>
    private readonly ushort[] quick = new ushort[1 << QuickLength];

    /// <summary>For each length: one more than the last code, moved to the left as if it had 16 bits.</summary>
    private readonly int[] ends = new int[LongestCode + 1];

    /// <summary>For each length: what to add to a code to get the place of its value.</summary>
    private readonly int[] offsets = new int[LongestCode + 1];

    private JpgCodeTable(byte[] values)
    {
        this.values = values;
    }

    /// <summary>Makes a table.</summary>
    /// <param name="counts">How many codes there are with 1 bit, 2 bits, and so on up to 16.</param>
    /// <param name="values">What the codes mean, from the shortest code to the longest.</param>
    /// <returns>The table, or null when there are more codes than can exist.</returns>
    public static JpgCodeTable? TryCreate(ReadOnlySpan<byte> counts, ReadOnlySpan<byte> values)
    {
        JpgCodeTable table = new(values.ToArray());
        int code = 0;
        int place = 0;

        for (int length = 1; length <= LongestCode; length++)
        {
            int count = counts[length - 1];

            if (code + count > 1 << length)
            {
                return null;
            }

            table.offsets[length] = place - code;
            table.FillQuick(code, length, values.Slice(place, count));
            code += count;
            place += count;
            table.ends[length] = code << (LongestCode - length);
            code <<= 1;
        }

        return table;
    }

    /// <summary>Finds the code with which the next bits begin.</summary>
    /// <param name="nextBits">The next 16 bits.</param>
    /// <param name="length">The length of the code, or 0 when there is no such code.</param>
    /// <returns>The value of the code.</returns>
    public byte Find(int nextBits, out int length)
    {
        int found = quick[nextBits >> (LongestCode - QuickLength)];

        if (found != 0)
        {
            length = found >> 8;
            return (byte)found;
        }

        return FindLong(nextBits, out length);
    }

    private byte FindLong(int nextBits, out int length)
    {
        for (length = QuickLength + 1; length <= LongestCode; length++)
        {
            if (nextBits < ends[length])
            {
                return values[(nextBits >> (LongestCode - length)) + offsets[length]];
            }
        }

        length = 0;
        return 0;
    }

    private void FillQuick(int firstCode, int length, ReadOnlySpan<byte> codeValues)
    {
        if (length > QuickLength)
        {
            return;
        }

        int beginnings = 1 << (QuickLength - length);

        for (int index = 0; index < codeValues.Length; index++)
        {
            quick.AsSpan((firstCode + index) * beginnings, beginnings).Fill((ushort)((length << 8) | codeValues[index]));
        }
    }
}
