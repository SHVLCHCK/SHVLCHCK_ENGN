// 261230_code
// 261230_documentation
using System.Buffers.Binary;
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Videos.Mp4;

/// <summary>A part of an .mp4 file with a name of four letters. Boxes can be inside each other.</summary>
/// <remarks>All numbers are read through this type, which refuses every place outside of the box. A damaged file can never do more than that.</remarks>
internal readonly ref struct Mp4Box
{
    private const int ShortHeaderLength = 8;
    private const int LongHeaderLength = 16;

    private readonly ReadOnlySpan<byte> contents;

    private Mp4Box(string name, ReadOnlySpan<byte> contents)
    {
        Name = name;
        this.contents = contents;
    }

    /// <summary>The four letters, such as <c>moov</c>.</summary>
    public string Name { get; }

    public int Length => contents.Length;

    /// <summary>Treats a whole file as one box, whose contents are the boxes of the file.</summary>
    public static Mp4Box FromFile(ReadOnlySpan<byte> file)
    {
        return new Mp4Box("file", file);
    }

    /// <summary>Creates the error for a file that cannot be read.</summary>
    public static ShvlchckException CreateError(string reason)
    {
        return new ShvlchckException(VideoErrorCodes.UnreadableVideo, $"The video could not be read. {reason}");
    }

    /// <summary>Finds the first box with a name directly inside this one.</summary>
    /// <param name="name">The four letters.</param>
    /// <param name="start">Where the first box begins, which is behind the numbers that some boxes have before.</param>
    public Mp4Box Get(string name, int start = 0)
    {
        return TryGet(name, out Mp4Box box, start)
            ? box
            : throw CreateError($"The part '{name}' is missing in '{Name}'.");
    }

    /// <summary>Looks for the first box with a name directly inside this one.</summary>
    public bool TryGet(string name, out Mp4Box box, int start = 0)
    {
        int place = start;

        while (place < contents.Length)
        {
            box = GetBoxAt(place, out place);

            if (box.Name == name)
            {
                return true;
            }
        }

        box = default;
        return false;
    }

    /// <summary>Reads the box that begins at a place inside this one.</summary>
    /// <param name="place">Where it begins.</param>
    /// <param name="next">Where the box after it begins.</param>
    public Mp4Box GetBoxAt(int place, out int next)
    {
        long length = ReadUnsigned(place);
        string name = ReadName(place + sizeof(uint));
        int headerLength = ShortHeaderLength;

        if (length == 1)
        {
            // The real length did not fit into 32 bits, or the program that made the file did not know that before.
            length = ReadLong(place + ShortHeaderLength);
            headerLength = LongHeaderLength;
        }
        else if (length == 0)
        {
            length = contents.Length - place;
        }

        if (length < headerLength || length > contents.Length - place)
        {
            throw CreateError($"The part '{name}' in '{Name}' ends outside of it, so the file is damaged or was cut off.");
        }

        next = place + (int)length;
        return new Mp4Box(name, contents[(place + headerLength)..next]);
    }

    public byte ReadByte(int place)
    {
        return Read(place, sizeof(byte))[0];
    }

    public ushort ReadShort(int place)
    {
        return BinaryPrimitives.ReadUInt16BigEndian(Read(place, sizeof(ushort)));
    }

    public uint ReadUnsigned(int place)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(Read(place, sizeof(uint)));
    }

    public int ReadInteger(int place)
    {
        return BinaryPrimitives.ReadInt32BigEndian(Read(place, sizeof(int)));
    }

    public long ReadLong(int place)
    {
        return BinaryPrimitives.ReadInt64BigEndian(Read(place, sizeof(long)));
    }

    /// <summary>Reads how many entries a table has, and checks that they are all there.</summary>
    /// <param name="place">Where the number is. The entries begin right after it.</param>
    /// <param name="entryLength">How many bytes one entry has.</param>
    public int ReadCount(int place, int entryLength)
    {
        uint count = ReadUnsigned(place);

        return count <= (contents.Length - place - sizeof(uint)) / entryLength
            ? (int)count
            : throw CreateError($"The table '{Name}' is shorter than it says.");
    }

    private string ReadName(int place)
    {
        return Encoding.Latin1.GetString(Read(place, sizeof(uint)));
    }

    private ReadOnlySpan<byte> Read(int place, int length)
    {
        return place >= 0 && length <= contents.Length - place
            ? contents.Slice(place, length)
            : throw CreateError($"The part '{Name}' is too short.");
    }
}
