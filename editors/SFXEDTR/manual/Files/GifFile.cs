// 261229_code
// 261229_documentation
using System.Buffers.Binary;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>One picture of an animation, and how long it is seen.</summary>
/// <param name="Picture">The picture.</param>
/// <param name="Hundredths">The time in hundredths of a second.</param>
internal readonly record struct Shot(Pixels Picture, int Hundredths);

/// <summary>Writes and reads GIF animations that never end.</summary>
/// <remarks>The format is described at https://www.w3.org/Graphics/GIF/spec-gif89a.txt.</remarks>
internal static class GifFile
{
    private const byte Extension = 0x21;
    private const byte PictureStart = 0x2C;
    private const byte End = 0x3B;
    private const byte ControlLabel = 0xF9;
    private const byte ApplicationLabel = 0xFF;

    /// <summary>The number that means "as in the picture before".</summary>
    private const byte Unchanged = 255;

    /// <summary>All 256 numbers are used, so each of them has 8 bits.</summary>
    private const int BitsPerNumber = 8;

    /// <summary>A pixel that changed less than this stays as it was. Nobody sees it, and the file gets much smaller.</summary>
    private const int LeastChange = 160;

    private static readonly byte[] LoopName = [.. "NETSCAPE2.0"u8];

    public static byte[] Write(IReadOnlyList<Shot> shots)
    {
        Pixels first = shots[0].Picture;
        ColorTable table = ColorTable.Create(shots.Select(shot => shot.Picture), Unchanged);
        TablePicture[] pictures = [.. shots.AsParallel().AsOrdered().Select(shot => TablePicture.Pattern(shot.Picture, table))];
        using MemoryStream file = new();
        file.Write("GIF89a"u8);
        WriteNumber(file, first.Width);
        WriteNumber(file, first.Height);
        file.Write([0xF7, 0, 0]);

        for (int index = 0; index < ColorTable.MostColors; index++)
        {
            Rgb color = index < table.Colors.Count ? table.Colors[index] : default;
            file.Write([color.Red, color.Green, color.Blue]);
        }

        file.Write([Extension, ApplicationLabel, (byte)LoopName.Length]);
        file.Write(LoopName);
        file.Write([3, 1, 0, 0, 0]);
        byte[]? seen = null;

        for (int index = 0; index < shots.Count; index++)
        {
            WriteShot(file, pictures[index], shots[index].Hundredths, table, ref seen);
        }

        file.WriteByte(End);
        return file.ToArray();
    }

    /// <summary>Reads an animation that <see cref="Write"/> wrote, picture by picture.</summary>
    public static IReadOnlyList<Shot> Read(byte[] contents)
    {
        const int HeaderLength = 13;
        int width = BinaryPrimitives.ReadUInt16LittleEndian(contents.AsSpan(6));
        int height = BinaryPrimitives.ReadUInt16LittleEndian(contents.AsSpan(8));
        ReadOnlySpan<byte> colors = contents.AsSpan(HeaderLength, ColorTable.MostColors * 3);
        int place = HeaderLength + colors.Length;
        Pixels seen = new(width, height);
        List<Shot> shots = [];
        int hundredths = 0;

        while (contents[place] != End)
        {
            if (contents[place] == Extension)
            {
                hundredths = contents[place + 1] == ControlLabel ? BinaryPrimitives.ReadUInt16LittleEndian(contents.AsSpan(place + 4)) : hundredths;
                place += 2;
                ReadBlocks(contents, ref place);
                continue;
            }

            Cutout part = new(ReadNumber(1), ReadNumber(3), ReadNumber(5), ReadNumber(7));
            place += 11;
            byte[] numbers = GifNumbers.Unpack(ReadBlocks(contents, ref place), BitsPerNumber, part.Width * part.Height);

            for (int index = 0; index < numbers.Length; index++)
            {
                int number = numbers[index];

                if (number != Unchanged)
                {
                    seen[part.Left + (index % part.Width), part.Top + (index / part.Width)] = new Rgb(colors[number * 3], colors[(number * 3) + 1], colors[(number * 3) + 2]);
                }
            }

            shots.Add(new Shot(seen.Cut(new Cutout(0, 0, width, height)), hundredths));

            int ReadNumber(int offset)
            {
                return BinaryPrimitives.ReadUInt16LittleEndian(contents.AsSpan(place + offset));
            }
        }

        return shots;
    }

    /// <summary>Says whether a file repeats for ever.</summary>
    public static bool Loops(byte[] contents)
    {
        int place = contents.AsSpan().IndexOf(LoopName);
        return place >= 0 && contents.AsSpan(place + LoopName.Length, 5).SequenceEqual((byte[])[3, 1, 0, 0, 0]);
    }

    private static byte[] ReadBlocks(byte[] contents, ref int place)
    {
        List<byte> bytes = [];

        while (contents[place] > 0)
        {
            bytes.AddRange(contents.AsSpan(place + 1, contents[place]));
            place += contents[place] + 1;
        }

        place++;
        return [.. bytes];
    }

    /// <summary>Writes only the part in which something changed.</summary>
    private static void WriteShot(MemoryStream file, TablePicture picture, int hundredths, ColorTable table, ref byte[]? seen)
    {
        byte[] numbers = picture.Numbers;
        Cutout part = new(0, 0, picture.Width, picture.Height);

        if (seen is not null)
        {
            numbers = [.. numbers];

            for (int index = 0; index < numbers.Length; index++)
            {
                bool isSame = Rgb.Distance(table.Colors[numbers[index]], table.Colors[seen[index]]) < LeastChange;
                seen[index] = isSame ? seen[index] : numbers[index];
                numbers[index] = isSame ? Unchanged : numbers[index];
            }

            part = FindChanged(numbers, picture.Width, picture.Height);
        }

        seen ??= [.. numbers];
        file.Write([Extension, ControlLabel, 4, 0b0000_0101]);
        WriteNumber(file, hundredths);
        file.Write([Unchanged, 0, PictureStart]);
        WriteNumber(file, part.Left);
        WriteNumber(file, part.Top);
        WriteNumber(file, part.Width);
        WriteNumber(file, part.Height);
        file.Write([0, BitsPerNumber]);
        byte[] cut = new byte[part.Width * part.Height];

        for (int y = 0; y < part.Height; y++)
        {
            numbers.AsSpan(((y + part.Top) * picture.Width) + part.Left, part.Width).CopyTo(cut.AsSpan(y * part.Width));
        }

        foreach (byte[] block in GifNumbers.Pack(cut, BitsPerNumber).Chunk(255))
        {
            file.WriteByte((byte)block.Length);
            file.Write(block);
        }

        file.WriteByte(0);
    }

    private static Cutout FindChanged(byte[] numbers, int width, int height)
    {
        (int left, int top, int right, int bottom) = (width, height, 0, 0);

        for (int index = 0; index < numbers.Length; index++)
        {
            if (numbers[index] != Unchanged)
            {
                left = Math.Min(left, index % width);
                right = Math.Max(right, (index % width) + 1);
                top = Math.Min(top, index / width);
                bottom = (index / width) + 1;
            }
        }

        // A picture in which nothing changed still needs one pixel, because it says how long it is seen.
        return right == 0 ? new Cutout(0, 0, 1, 1) : new Cutout(left, top, right - left, bottom - top);
    }

    private static void WriteNumber(MemoryStream file, int number)
    {
        file.Write([(byte)number, (byte)(number >> 8)]);
    }
}
