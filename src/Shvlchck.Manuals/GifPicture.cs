// 261229_code
// 261229_documentation
using System.Buffers.Binary;

namespace Shvlchck.Manuals;

/// <summary>The pixels of a picture, row by row from the top, with red, green, blue and alpha for each.</summary>
internal sealed record PicturePixels(int Width, int Height, byte[] Values);

/// <summary>Reads the first picture of a GIF. The engine plays no animations, so a page shows only that one.</summary>
internal static class GifPicture
{
    private const int HeadLength = 13;
    private const int FrameHeadLength = 10;
    private const int BytesPerPixel = 4;
    private const int LongestCode = 12;

    private const byte ExtensionMark = 0x21;
    private const byte ControlLabel = 0xF9;
    private const byte FrameMark = 0x2C;
    private const byte EndMark = 0x3B;

    private const byte TableFlag = 0x80;
    private const byte InterlacedFlag = 0x40;

    /// <summary>Says whether a file is a GIF.</summary>
    public static bool IsGif(ReadOnlySpan<byte> file)
    {
        return file.StartsWith("GIF8"u8);
    }

    /// <summary>Gives a GIF that has only the first picture of another one. Its data is copied and not packed again.</summary>
    /// <exception cref="InvalidDataException">Thrown when the file is damaged.</exception>
    public static byte[] KeepFirst(ReadOnlySpan<byte> gif)
    {
        Frame frame = FindFirst(gif);
        return [.. gif[..frame.HeadEnd], .. gif[frame.ControlStart..frame.ControlEnd], .. gif[frame.Start..frame.End], EndMark];
    }

    /// <summary>Reads the first picture.</summary>
    /// <exception cref="InvalidDataException">Thrown when the file is damaged.</exception>
    public static PicturePixels Read(ReadOnlySpan<byte> gif)
    {
        Frame frame = FindFirst(gif);
        ReadOnlySpan<byte> head = gif.Slice(frame.Start, FrameHeadLength);
        int left = BinaryPrimitives.ReadUInt16LittleEndian(head[1..]);
        int top = BinaryPrimitives.ReadUInt16LittleEndian(head[3..]);
        int width = BinaryPrimitives.ReadUInt16LittleEndian(head[5..]);
        int height = BinaryPrimitives.ReadUInt16LittleEndian(head[7..]);
        PicturePixels picture = CreateEmpty(gif);
        byte[] numbers = Unpack(gif[frame.DataStart..frame.End], width * height);
        ReadOnlySpan<byte> colors = gif.Slice(frame.ColorsStart, frame.ColorsLength);

        for (int index = 0; index < numbers.Length; index++)
        {
            int row = (head[9] & InterlacedFlag) == 0 ? index / width : FindInterlacedRow(index / width, height);
            int x = left + (index % width);
            int y = top + row;

            if (numbers[index] != frame.SeeThroughNumber && x < picture.Width && y < picture.Height)
            {
                SetPixel(picture, x, y, colors, numbers[index]);
            }
        }

        return picture;
    }

    private static PicturePixels CreateEmpty(ReadOnlySpan<byte> gif)
    {
        int width = BinaryPrimitives.ReadUInt16LittleEndian(gif[6..]);
        int height = BinaryPrimitives.ReadUInt16LittleEndian(gif[8..]);
        return width > 0 && height > 0 ? new PicturePixels(width, height, new byte[width * height * BytesPerPixel]) : throw CreateDamageError();
    }

    private static void SetPixel(PicturePixels picture, int x, int y, ReadOnlySpan<byte> colors, int number)
    {
        const int BytesPerColor = 3;

        if ((number + 1) * BytesPerColor > colors.Length)
        {
            throw CreateDamageError();
        }

        Span<byte> pixel = picture.Values.AsSpan(((y * picture.Width) + x) * BytesPerPixel, BytesPerPixel);
        colors.Slice(number * BytesPerColor, BytesPerColor).CopyTo(pixel);
        pixel[^1] = byte.MaxValue;
    }

    /// <summary>Goes through the parts of the file until the first picture ends.</summary>
    private static Frame FindFirst(ReadOnlySpan<byte> gif)
    {
        try
        {
            if (!IsGif(gif))
            {
                throw CreateDamageError();
            }

            int headEnd = HeadLength + MeasureTable(gif[10]);
            Frame frame = new() { HeadEnd = headEnd, ColorsStart = HeadLength, ColorsLength = headEnd - HeadLength, SeeThroughNumber = -1 };
            int place = headEnd;

            while (gif[place] == ExtensionMark)
            {
                int end = SkipData(gif, place + 2);

                if (gif[place + 1] == ControlLabel)
                {
                    bool isSeeThrough = (gif[place + 3] & 1) != 0;
                    frame = frame with { ControlStart = place, ControlEnd = end, SeeThroughNumber = isSeeThrough ? gif[place + 6] : -1 };
                }

                place = end;
            }

            return gif[place] == FrameMark ? FindEnd(gif, frame with { Start = place }) : throw CreateDamageError();
        }
        catch (Exception exception) when (exception is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            throw CreateDamageError();
        }
    }

    private static Frame FindEnd(ReadOnlySpan<byte> gif, Frame frame)
    {
        int tableLength = MeasureTable(gif[frame.Start + FrameHeadLength - 1]);
        int dataStart = frame.Start + FrameHeadLength + tableLength;
        Frame whole = frame with { DataStart = dataStart, End = SkipData(gif, dataStart + 1) };
        return tableLength == 0 ? whole : whole with { ColorsStart = frame.Start + FrameHeadLength, ColorsLength = tableLength };
    }

    private static int MeasureTable(byte flags)
    {
        return (flags & TableFlag) == 0 ? 0 : 3 * (2 << (flags & 7));
    }

    /// <summary>Data is in pieces that each begin with their length. An empty one ends it.</summary>
    private static int SkipData(ReadOnlySpan<byte> gif, int place)
    {
        while (gif[place] != 0)
        {
            place += gif[place] + 1;
        }

        return place + 1;
    }

    /// <summary>Unpacks the numbers of the colors, which GIF files store with the method LZW.</summary>
    private static byte[] Unpack(ReadOnlySpan<byte> data, int count)
    {
        int firstLength = data[0];

        if (firstLength is < 2 or > 8)
        {
            throw CreateDamageError();
        }

        int clearCode = 1 << firstLength;
        byte[] numbers = new byte[count];
        int[] before = new int[1 << LongestCode];
        byte[] last = new byte[1 << LongestCode];
        Span<byte> turned = stackalloc byte[(1 << LongestCode) + 1];
        BitQueue bits = new(data[1..]);
        int length = firstLength + 1;
        int next = clearCode + 2;
        int previous = -1;
        byte first = 0;
        int written = 0;

        while (written < count && bits.TryRead(length, out int code) && code != clearCode + 1)
        {
            if (code == clearCode)
            {
                length = firstLength + 1;
                next = clearCode + 2;
                previous = -1;
                continue;
            }

            if (code > next || (code == next && previous < 0))
            {
                throw CreateDamageError();
            }

            // A code that is not known yet is the one before with its own first number behind it.
            int turnedCount = 0;
            int rest = code;

            if (code == next)
            {
                turned[turnedCount++] = first;
                rest = previous;
            }

            while (rest >= clearCode)
            {
                turned[turnedCount++] = last[rest];
                rest = before[rest];
            }

            first = (byte)rest;
            turned[turnedCount++] = first;

            while (turnedCount > 0 && written < count)
            {
                numbers[written++] = turned[--turnedCount];
            }

            if (previous >= 0 && next < before.Length)
            {
                before[next] = previous;
                last[next] = first;
                next++;
                length += next == 1 << length && length < LongestCode ? 1 : 0;
            }

            previous = code;
        }

        return written == count ? numbers : throw CreateDamageError();
    }

    /// <summary>The rows of some files are in the order 0, 8, 16 and so on, then 4, 12, then 2, 6, and last 1, 3.</summary>
    private static int FindInterlacedRow(int index, int height)
    {
        ReadOnlySpan<(int First, int Step)> rounds = [(0, 8), (4, 8), (2, 4), (1, 2)];

        foreach ((int first, int step) in rounds)
        {
            int count = Math.Max(0, (height - first + step - 1) / step);

            if (index < count)
            {
                return first + (index * step);
            }

            index -= count;
        }

        return height;
    }

    private static InvalidDataException CreateDamageError()
    {
        return new InvalidDataException("The GIF is damaged. Make the file again.");
    }

    /// <summary>Where the parts of the first picture are in the file.</summary>
    private readonly record struct Frame
    {
        public int HeadEnd { get; init; }

        public int ControlStart { get; init; }

        public int ControlEnd { get; init; }

        public int Start { get; init; }

        public int DataStart { get; init; }

        public int End { get; init; }

        public int ColorsStart { get; init; }

        public int ColorsLength { get; init; }

        /// <summary>The number of the color that is not painted, or -1.</summary>
        public int SeeThroughNumber { get; init; }
    }

    /// <summary>Reads codes of any length out of the pieces of data.</summary>
    private ref struct BitQueue(ReadOnlySpan<byte> pieces)
    {
        private readonly ReadOnlySpan<byte> pieces = pieces;
        private int place;
        private int leftInPiece;
        private int waiting;
        private int waitingCount;

        public bool TryRead(int length, out int code)
        {
            while (waitingCount < length)
            {
                if (leftInPiece == 0)
                {
                    leftInPiece = place < pieces.Length ? pieces[place++] : 0;

                    if (leftInPiece == 0)
                    {
                        code = 0;
                        return false;
                    }
                }

                waiting |= pieces[place++] << waitingCount;
                waitingCount += 8;
                leftInPiece--;
            }

            code = waiting & ((1 << length) - 1);
            waiting >>= length;
            waitingCount -= length;
            return true;
        }
    }
}
