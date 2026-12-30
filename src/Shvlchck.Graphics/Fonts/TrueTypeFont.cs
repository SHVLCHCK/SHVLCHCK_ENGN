// 261228_code
// 261228_documentation
using System.Buffers.Binary;
using System.Text;

namespace Shvlchck.Graphics.Fonts;

/// <summary>Reads the outlines and sizes of the characters from the contents of a TrueType file.</summary>
/// <remarks>
/// It follows the TrueType and OpenType specifications: the head, hhea, maxp, hmtx, cmap, loca and glyf tables. It fits no outline to the
/// pixels and moves no pairs of letters closer together. It is taken over from the Soundtrack Editor.
/// </remarks>
internal sealed class TrueTypeFont
{
    /// <summary>A shape can be made of other shapes. More levels than this only happen in a damaged file.</summary>
    private const int DeepestParts = 8;

    private readonly byte[] data;
    private readonly int outlines;
    private readonly int outlinePlaces;
    private readonly int widths;
    private readonly int characterMap;
    private readonly bool hasLongPlaces;
    private readonly int shapeCount;
    private readonly int widthCount;

    /// <param name="data">The contents of a .ttf file.</param>
    /// <exception cref="InvalidDataException">
    /// Thrown when it is something else, or lacks a part that every font needs.
    /// </exception>
    public TrueTypeFont(byte[] data)
    {
        this.data = data;

        if (data.Length < 12 || ReadUInt32(0) is not (0x00010000 or 0x74727565))
        {
            throw new InvalidDataException("It is not a TrueType font.");
        }

        Dictionary<string, int> tables = ReadTables();
        int head = FindTable(tables, "head");
        int horizontalHeader = FindTable(tables, "hhea");
        outlines = FindTable(tables, "glyf");
        outlinePlaces = FindTable(tables, "loca");
        widths = FindTable(tables, "hmtx");
        UnitsPerEm = ReadUInt16(head + 18);
        hasLongPlaces = ReadInt16(head + 50) != 0;
        Ascent = ReadInt16(horizontalHeader + 4);
        Descent = ReadInt16(horizontalHeader + 6);
        widthCount = ReadUInt16(horizontalHeader + 34);
        shapeCount = ReadUInt16(FindTable(tables, "maxp") + 4);
        characterMap = FindCharacterMap(FindTable(tables, "cmap"));

        if (UnitsPerEm == 0 || widthCount == 0 || Ascent <= Descent)
        {
            throw new InvalidDataException("It says that its characters have no size.");
        }
    }

    /// <summary>Gets how many units of the outlines the size of the font is.</summary>
    public int UnitsPerEm { get; }

    /// <summary>Gets the distance from the baseline up to the top of the tallest letters, in units.</summary>
    public int Ascent { get; }

    /// <summary>Gets the distance from the baseline to the bottom of the lowest letters, in units. It is below 0.</summary>
    public int Descent { get; }

    /// <summary>Gives every character up to a limit that the font has, with the number of its shape.</summary>
    /// <param name="last">The highest character to look for.</param>
    public IEnumerable<(Rune Character, int Shape)> FindCharacters(int last)
    {
        int segmentCount = ReadUInt16(characterMap + 6) / 2;

        for (int segment = 0; segment < segmentCount; segment++)
        {
            int end = ReadUInt16(characterMap + 14 + (segment * 2));
            int start = ReadUInt16(characterMap + 16 + (segmentCount * 2) + (segment * 2));

            for (int code = start; code <= Math.Min(end, last); code++)
            {
                int shape = FindShape(code, segment, segmentCount, start);

                if (shape != 0 && Rune.IsValid(code))
                {
                    yield return (new Rune(code), shape);
                }
            }
        }
    }

    /// <summary>Gives how far to the right the next character starts, in units.</summary>
    public int GetAdvance(int shape)
    {
        return ReadUInt16(widths + (Math.Min(shape, widthCount - 1) * 4));
    }

    /// <summary>Gives the closed lines around a shape. A space has none.</summary>
    public List<List<OutlinePoint>> GetOutline(int shape)
    {
        return ReadOutline(shape, depth: 0);
    }

    private Dictionary<string, int> ReadTables()
    {
        Dictionary<string, int> tables = [];
        int count = ReadUInt16(4);

        for (int index = 0; index < count; index++)
        {
            int record = 12 + (index * 16);
            tables[Encoding.ASCII.GetString(data, record, 4)] = checked((int)ReadUInt32(record + 8));
        }

        return tables;
    }

    private static int FindTable(Dictionary<string, int> tables, string name)
    {
        return tables.TryGetValue(name, out int place)
            ? place
            : throw new InvalidDataException($"It has no '{name}' table. Only fonts with TrueType outlines work.");
    }

    /// <summary>Finds the table of format 4, which has all characters up to U+FFFF and is in nearly every font.</summary>
    private int FindCharacterMap(int table)
    {
        int count = ReadUInt16(table + 2);

        for (int index = 0; index < count; index++)
        {
            int record = table + 4 + (index * 8);
            int platform = ReadUInt16(record);
            int encoding = ReadUInt16(record + 2);
            int place = table + checked((int)ReadUInt32(record + 4));
            bool isUnicode = platform == 0 || (platform == 3 && encoding == 1);

            if (isUnicode && ReadUInt16(place) == 4)
            {
                return place;
            }
        }

        throw new InvalidDataException("It does not say which shape belongs to which character.");
    }

    private int FindShape(int code, int segment, int segmentCount, int start)
    {
        int shifts = characterMap + 16 + (segmentCount * 4);
        int listPlaces = shifts + (segmentCount * 2);
        int shift = ReadInt16(shifts + (segment * 2));
        int listPlace = ReadUInt16(listPlaces + (segment * 2));

        if (listPlace == 0)
        {
            return (code + shift) & 0xFFFF;
        }

        int shape = ReadUInt16(listPlaces + (segment * 2) + listPlace + ((code - start) * 2));
        return shape == 0 ? 0 : (shape + shift) & 0xFFFF;
    }

    private (int Start, int End) FindOutline(int shape)
    {
        if (shape < 0 || shape >= shapeCount)
        {
            return (0, 0);
        }

        return hasLongPlaces
            ? (checked((int)ReadUInt32(outlinePlaces + (shape * 4))), checked((int)ReadUInt32(outlinePlaces + (shape * 4) + 4)))
            : (ReadUInt16(outlinePlaces + (shape * 2)) * 2, ReadUInt16(outlinePlaces + (shape * 2) + 2) * 2);
    }

    private List<List<OutlinePoint>> ReadOutline(int shape, int depth)
    {
        (int start, int end) = FindOutline(shape);

        if (end <= start || depth > DeepestParts)
        {
            return [];
        }

        int place = outlines + start;
        int contourCount = ReadInt16(place);
        return contourCount >= 0
            ? ReadContours(place + 10, contourCount)
            : ReadParts(place + 10, depth);
    }

    /// <summary>Reads a shape that is made of others, such as ä from a and two dots. Each one is moved, and maybe made larger.</summary>
    private List<List<OutlinePoint>> ReadParts(int place, int depth)
    {
        List<List<OutlinePoint>> contours = [];
        PartFlags flags;

        do
        {
            flags = (PartFlags)ReadUInt16(place);
            int shape = ReadUInt16(place + 2);
            place += 4;
            (float moveX, float moveY) = ReadMove(flags, ref place);
            (float xToX, float xToY, float yToX, float yToY) = ReadScale(flags, ref place);

            foreach (List<OutlinePoint> contour in ReadOutline(shape, depth + 1))
            {
                contours.Add(
                [
                    .. contour.Select(point => new OutlinePoint(
                        (xToX * point.X) + (yToX * point.Y) + moveX, (xToY * point.X) + (yToY * point.Y) + moveY, point.IsOnLine)),
                ]);
            }
        }
        while (flags.HasFlag(PartFlags.HasMoreParts));

        return contours;
    }

    private (float X, float Y) ReadMove(PartFlags flags, ref int place)
    {
        bool isLong = flags.HasFlag(PartFlags.HasLongNumbers);
        int start = place;
        place += isLong ? 4 : 2;

        // Otherwise the numbers name two points that lie on each other, which fonts hardly use.
        if (!flags.HasFlag(PartFlags.IsMove))
        {
            return (0f, 0f);
        }

        return isLong ? (ReadInt16(start), ReadInt16(start + 2)) : ((sbyte)data[start], (sbyte)data[start + 1]);
    }

    private (float XToX, float XToY, float YToX, float YToY) ReadScale(PartFlags flags, ref int place)
    {
        int start = place;

        if (flags.HasFlag(PartFlags.HasScale))
        {
            place += 2;
            float scale = ReadFraction(start);
            return (scale, 0f, 0f, scale);
        }

        if (flags.HasFlag(PartFlags.HasTwoScales))
        {
            place += 4;
            return (ReadFraction(start), 0f, 0f, ReadFraction(start + 2));
        }

        if (flags.HasFlag(PartFlags.HasMatrix))
        {
            place += 8;
            return (ReadFraction(start), ReadFraction(start + 2), ReadFraction(start + 4), ReadFraction(start + 6));
        }

        return (1f, 0f, 0f, 1f);
    }

    private List<List<OutlinePoint>> ReadContours(int place, int contourCount)
    {
        if (contourCount == 0)
        {
            return [];
        }

        int pointCount = ReadUInt16(place + ((contourCount - 1) * 2)) + 1;
        int hintLength = ReadUInt16(place + (contourCount * 2));
        int cursor = place + (contourCount * 2) + 2 + hintLength;
        PointFlags[] flags = ReadPointFlags(pointCount, ref cursor);
        int[] places = ReadPlaces(flags, PointFlags.HasShortX, PointFlags.RepeatsX, ref cursor);
        int[] heights = ReadPlaces(flags, PointFlags.HasShortY, PointFlags.RepeatsY, ref cursor);

        List<List<OutlinePoint>> contours = [];
        int first = 0;

        for (int contour = 0; contour < contourCount; contour++)
        {
            int last = ReadUInt16(place + (contour * 2));
            List<OutlinePoint> points = [];

            for (int index = first; index <= last; index++)
            {
                points.Add(new OutlinePoint(places[index], heights[index], flags[index].HasFlag(PointFlags.IsOnLine)));
            }

            contours.Add(points);
            first = last + 1;
        }

        return contours;
    }

    private PointFlags[] ReadPointFlags(int count, ref int cursor)
    {
        PointFlags[] flags = new PointFlags[count];
        int index = 0;

        while (index < count)
        {
            PointFlags flag = (PointFlags)data[cursor++];
            int repeats = flag.HasFlag(PointFlags.IsRepeated) ? data[cursor++] : 0;

            for (int repeat = 0; repeat <= repeats && index < count; repeat++)
            {
                flags[index++] = flag;
            }
        }

        return flags;
    }

    /// <summary>Reads one part of all places. Each number is the distance from the point before.</summary>
    private int[] ReadPlaces(PointFlags[] flags, PointFlags isShort, PointFlags isSameOrAbove, ref int cursor)
    {
        int[] places = new int[flags.Length];
        int place = 0;

        for (int index = 0; index < flags.Length; index++)
        {
            if (flags[index].HasFlag(isShort))
            {
                int distance = data[cursor++];
                place += flags[index].HasFlag(isSameOrAbove) ? distance : -distance;
            }
            else if (!flags[index].HasFlag(isSameOrAbove))
            {
                place += ReadInt16(cursor);
                cursor += 2;
            }

            places[index] = place;
        }

        return places;
    }

    private ushort ReadUInt16(int place)
    {
        return BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(place, 2));
    }

    private short ReadInt16(int place)
    {
        return BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(place, 2));
    }

    private uint ReadUInt32(int place)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(place, 4));
    }

    private float ReadFraction(int place)
    {
        return ReadInt16(place) / 16384f;
    }

    /// <summary>What the file says about a part of a shape. The names of the specification are longer.</summary>
    [Flags]
    private enum PartFlags
    {
        HasLongNumbers = 0x1,
        IsMove = 0x2,
        HasScale = 0x8,
        HasMoreParts = 0x20,
        HasTwoScales = 0x40,
        HasMatrix = 0x80,
    }

    /// <summary>What the file says about a point. The two "repeats" mean "above 0" for a short number.</summary>
    [Flags]
    private enum PointFlags
    {
        IsOnLine = 0x1,
        HasShortX = 0x2,
        HasShortY = 0x4,
        IsRepeated = 0x8,
        RepeatsX = 0x10,
        RepeatsY = 0x20,
    }
}

/// <summary>A point of an outline, in units of the font. Y points up from the baseline.</summary>
/// <param name="X">How far to the right it is.</param>
/// <param name="Y">How far up it is.</param>
/// <param name="IsOnLine">False when the line only bends towards it.</param>
internal readonly record struct OutlinePoint(float X, float Y, bool IsOnLine);
