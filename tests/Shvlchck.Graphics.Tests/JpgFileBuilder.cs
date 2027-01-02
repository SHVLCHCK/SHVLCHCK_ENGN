// 270101_code
// 270101_documentation
using Shvlchck.Graphics.Jpg;

namespace Shvlchck.Graphics.Tests;

/// <summary>Puts JPG files together piece by piece, so that tests can make every kind, and broken ones too.</summary>
/// <remarks>Its tables are as simple as possible: all steps are 1, each code for a first number has 4 bits, and each other code has 8.</remarks>
internal sealed class JpgFileBuilder
{
    private const int FirstCodeBits = 4;
    private const int OtherCodeBits = 8;

    /// <summary>How many zeros come first is in the upper half, and how many bits the number has in the lower one.</summary>
    private static readonly byte[] OtherValues =
        [0x00, 0xF0, .. Enumerable.Range(0, 160).Select(index => (byte)((index / 10 << 4) | ((index % 10) + 1)))];

    private readonly List<byte> file = [0xFF, 0xD8];
    private readonly List<bool> bits = [];

    public JpgFileBuilder AddPart(byte marker, params byte[] data)
    {
        int length = data.Length + 2;
        file.AddRange([0xFF, marker, (byte)(length >> 8), (byte)length, .. data]);
        return this;
    }

    /// <summary>Adds the tables that all pictures of the builder use.</summary>
    public JpgFileBuilder AddTables()
    {
        AddPart(0xDB, [0, .. Enumerable.Repeat((byte)1, 64)]);
        AddPart(0xC4, [0x00, .. CountCodes(FirstCodeBits, 12), .. Enumerable.Range(0, 12).Select(size => (byte)size)]);
        return AddPart(0xC4, [0x10, .. CountCodes(OtherCodeBits, OtherValues.Length), .. OtherValues]);
    }

    /// <param name="width">The width of the picture.</param>
    /// <param name="height">The height of the picture.</param>
    /// <param name="samplings">For each part of the picture: how many blocks it has to the right and down, such as 0x21.</param>
    public JpgFileBuilder AddHeader(int width, int height, params byte[] samplings)
    {
        return AddPart(0xC0, CreateHeader(width, height, samplings));
    }

    public static byte[] CreateHeader(int width, int height, params byte[] samplings)
    {
        return
        [
            8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, (byte)samplings.Length,
            .. samplings.SelectMany((sampling, index) => new byte[] { (byte)(index + 1), sampling, 0 }),
        ];
    }

    /// <summary>Begins the pixels of some parts of the picture, which are counted from 1.</summary>
    public JpgFileBuilder StartScan(params byte[] ids)
    {
        return AddPart(0xDA, [(byte)ids.Length, .. ids.SelectMany(id => new byte[] { id, 0 }), 0, 63, 0]);
    }

    /// <summary>Adds a block.</summary>
    /// <param name="first">How much its first number differs from that of the block before.</param>
    /// <param name="others">Its other numbers, in the order of the file. Those that are left out are 0.</param>
    public JpgFileBuilder AddBlock(int first, params int[] others)
    {
        AddNumber(CountBits(first), FirstCodeBits, first);
        int zeros = 0;

        foreach (int number in others)
        {
            if (number == 0)
            {
                zeros++;
                continue;
            }

            for (; zeros >= 16; zeros -= 16)
            {
                AddBits(Array.IndexOf(OtherValues, (byte)0xF0), OtherCodeBits);
            }

            int size = CountBits(number);
            AddNumber(Array.IndexOf(OtherValues, (byte)((zeros << 4) | size)), OtherCodeBits, number);
            zeros = 0;
        }

        if (others.Length < 63 || zeros > 0)
        {
            AddBits(0, OtherCodeBits);
        }

        return this;
    }

    public JpgFileBuilder AddBits(int value, int count)
    {
        for (int bit = count - 1; bit >= 0; bit--)
        {
            bits.Add(((value >> bit) & 1) == 1);
        }

        return this;
    }

    /// <summary>Writes the pixels so far. The last byte is filled with ones, and after 0xFF comes a 0.</summary>
    public JpgFileBuilder EndScan()
    {
        foreach (bool[] part in bits.Chunk(8))
        {
            byte value = (byte)Enumerable.Range(0, 8).Sum(index => index >= part.Length || part[index] ? 0x80 >> index : 0);
            file.Add(value);

            if (value == 0xFF)
            {
                file.Add(0);
            }
        }

        bits.Clear();
        return this;
    }

    public JpgFileBuilder AddRestart(int number)
    {
        EndScan();
        file.AddRange([0xFF, (byte)(JpgFormat.FirstRestart + number)]);
        return this;
    }

    public byte[] Build()
    {
        EndScan();
        return [.. file, 0xFF, 0xD9];
    }

    private static byte[] CountCodes(int bits, int count)
    {
        byte[] counts = new byte[16];
        counts[bits - 1] = (byte)count;
        return counts;
    }

    private static int CountBits(int number)
    {
        return number == 0 ? 0 : (int)Math.Log2(Math.Abs(number)) + 1;
    }

    private void AddNumber(int code, int codeBits, int number)
    {
        int size = CountBits(number);
        AddBits(code, codeBits);
        AddBits(number < 0 ? number + (1 << size) - 1 : number, size);
    }
}
