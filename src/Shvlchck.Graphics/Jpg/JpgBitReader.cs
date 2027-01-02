// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics.Jpg;

/// <summary>Reads the packed pixels of a JPG picture bit by bit, until the next marker.</summary>
internal ref struct JpgBitReader(ReadOnlySpan<byte> file, int position)
{
    private const int MostBits = 64;

    private readonly ReadOnlySpan<byte> file = file;

    /// <summary>The next bits, with the first of them at the top.</summary>
    private ulong bits;

    private int bitCount;

    /// <summary>How many of the bits are not from the file, because it had no more.</summary>
    private int inventedCount;

    /// <summary>Gets where the next byte is that was not read yet. After the last bit it is at the next marker.</summary>
    public int Position { get; private set; } = position;

    /// <summary>Gets whether more bits were used than there are.</summary>
    public readonly bool IsPastEnd => bitCount < inventedCount;

    /// <summary>Gets whether the file has no more bits, so that the next ones are not from it.</summary>
    public readonly bool HasReachedEnd => inventedCount > 0;

    /// <summary>Reads the value of the next code.</summary>
    /// <param name="table">The table with the codes.</param>
    /// <param name="value">The value.</param>
    /// <returns>Whether there is such a code.</returns>
    public bool TryReadCode(JpgCodeTable table, out int value)
    {
        Fill(JpgCodeTable.LongestCode);
        value = table.Find((int)(bits >> (MostBits - JpgCodeTable.LongestCode)), out int length);
        Skip(length);
        return length > 0;
    }

    /// <summary>Reads a number that has as many bits as its size says. The first half of each size are negative numbers.</summary>
    /// <param name="size">From 0 to 15 bits.</param>
    /// <returns>The number.</returns>
    public int ReadNumber(int size)
    {
        if (size == 0)
        {
            return 0;
        }

        Fill(size);
        int number = (int)(bits >> (MostBits - size));
        Skip(size);
        return number >= 1 << (size - 1) ? number : number - (1 << size) + 1;
    }

    /// <summary>Goes on behind the next restart marker, where the bits begin anew.</summary>
    /// <returns>Whether there is one.</returns>
    public bool TryRestart()
    {
        bits = 0;
        bitCount = 0;
        inventedCount = 0;

        while (Position + 1 < file.Length && file[Position] == JpgFormat.MarkerStart && file[Position + 1] == JpgFormat.MarkerStart)
        {
            Position++;
        }

        bool isThere = Position + 1 < file.Length && file[Position] == JpgFormat.MarkerStart
            && file[Position + 1] is >= JpgFormat.FirstRestart and <= JpgFormat.LastRestart;
        Position += isThere ? 2 : 0;
        return isThere;
    }

    private void Skip(int count)
    {
        bits <<= count;
        bitCount -= count;
    }

    private void Fill(int needed)
    {
        if (bitCount >= needed)
        {
            return;
        }

        while (bitCount <= MostBits - 8)
        {
            bits |= (ulong)ReadByte() << (MostBits - 8 - bitCount);
            bitCount += 8;
        }
    }

    /// <summary>A byte 0xFF in the pixels is followed by a 0, so that it is not mistaken for a marker.</summary>
    private byte ReadByte()
    {
        if (Position < file.Length && file[Position] != JpgFormat.MarkerStart)
        {
            return file[Position++];
        }

        if (Position + 1 < file.Length && file[Position + 1] == 0)
        {
            Position += 2;
            return JpgFormat.MarkerStart;
        }

        inventedCount += 8;
        return 0;
    }
}
