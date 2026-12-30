// 261229_code
// 261229_documentation
namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Packs the numbers of a picture as a GIF file has them: each code stands for a row of numbers that was there before.</summary>
internal static class GifNumbers
{
    /// <summary>A code has at most 12 bits.</summary>
    private const int MostCodes = 4096;

    public static byte[] Pack(ReadOnlySpan<byte> numbers, int bitsPerNumber)
    {
        int clear = 1 << bitsPerNumber;
        int end = clear + 1;
        Dictionary<(int Row, byte Next), int> rows = [];
        BitWriter bits = new();
        int size = bitsPerNumber + 1;
        int nextCode = end + 1;
        bits.Write(clear, size);
        int row = numbers[0];

        foreach (byte number in numbers[1..])
        {
            if (rows.TryGetValue((row, number), out int longer))
            {
                row = longer;
                continue;
            }

            bits.Write(row, size);

            if (nextCode < MostCodes)
            {
                // A reader learns each row one code later, so the codes get longer only after the next one.
                size += nextCode == 1 << size ? 1 : 0;
                rows.Add((row, number), nextCode++);
            }
            else
            {
                bits.Write(clear, size);
                rows.Clear();
                size = bitsPerNumber + 1;
                nextCode = end + 1;
            }

            row = number;
        }

        bits.Write(row, size);

        // The reader has learned one more row by now, which can make the last code longer.
        size += nextCode == 1 << size && size < 12 ? 1 : 0;
        bits.Write(end, size);
        return bits.ToArray();
    }

    public static byte[] Unpack(ReadOnlySpan<byte> packed, int bitsPerNumber, int count)
    {
        int clear = 1 << bitsPerNumber;
        byte[] numbers = new byte[count];
        List<(int Start, int Length)> rows = [];
        int size = bitsPerNumber + 1;
        int bit = 0;
        int filled = 0;
        (int Start, int Length)? before = null;

        while (filled < count)
        {
            int code = 0;

            for (int index = 0; index < size; index++, bit++)
            {
                code |= ((packed[bit >> 3] >> (bit & 7)) & 1) << index;
            }

            if (code == clear)
            {
                rows.Clear();
                size = bitsPerNumber + 1;
                before = null;
                continue;
            }

            int start = filled;

            if (code < clear)
            {
                numbers[filled++] = (byte)code;
            }
            else
            {
                // A row that is not known yet is the one before and its own first number.
                (int from, int length) = code - clear - 2 < rows.Count ? rows[code - clear - 2] : (before!.Value.Start, before.Value.Length + 1);

                for (int index = 0; index < length; index++)
                {
                    numbers[filled++] = numbers[from + index];
                }
            }

            if (before is (int Start, int Length) known && rows.Count + clear + 2 < MostCodes)
            {
                rows.Add((known.Start, known.Length + 1));
                size += rows.Count + clear + 2 == 1 << size && size < 12 ? 1 : 0;
            }

            before = (start, filled - start);
        }

        return numbers;
    }

    private sealed class BitWriter
    {
        private readonly List<byte> bytes = [];
        private int waiting;
        private int waitingBits;

        public void Write(int code, int size)
        {
            waiting |= code << waitingBits;
            waitingBits += size;

            while (waitingBits >= 8)
            {
                bytes.Add((byte)waiting);
                waiting >>= 8;
                waitingBits -= 8;
            }
        }

        public byte[] ToArray()
        {
            return waitingBits > 0 ? [.. bytes, (byte)waiting] : [.. bytes];
        }
    }
}
