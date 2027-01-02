// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics.Jpg;

/// <summary>Reads JPG pictures of the kind "baseline", which nearly every program saves. It is our own code, written from the standard.</summary>
internal ref struct JpgDecoder
{
    private const int TableCount = 4;

    /// <summary>A block needs at least two codes with one bit each.</summary>
    private const int MostBlocksPerByte = 4;

    private readonly ReadOnlySpan<byte> file;
    private readonly JpgErrors errors;
    private readonly int[]?[] steps = new int[]?[TableCount];
    private readonly JpgCodeTable?[] firstCodes = new JpgCodeTable?[TableCount];
    private readonly JpgCodeTable?[] otherCodes = new JpgCodeTable?[TableCount];
    private int position;
    private int unitsBetweenRestarts;
    private JpgFrame? frame;

    /// <summary>Whether the file says that it has red, green and blue, and not a brightness with two parts for the color.</summary>
    private bool saysRedGreenBlue;

    private JpgDecoder(ReadOnlySpan<byte> file, JpgErrors errors)
    {
        this.file = file;
        this.errors = errors;
    }

    public static Image Decode(ReadOnlySpan<byte> file, string fileName)
    {
        JpgErrors errors = new(fileName);

        if (!JpgFormat.IsJpg(file))
        {
            throw errors.Create("It is not a JPG picture.");
        }

        return new JpgDecoder(file, errors).ReadParts();
    }

    private Image ReadParts()
    {
        position = 2;

        while (true)
        {
            byte marker = ReadMarker();

            if (marker == JpgFormat.End)
            {
                return Paint();
            }

            ReadOnlySpan<byte> part = ReadPart();
            ReadPart(marker, part);
        }
    }

    private void ReadPart(byte marker, ReadOnlySpan<byte> part)
    {
        switch (marker)
        {
            case JpgFormat.BaselineFrame or JpgFormat.ExtendedFrame:
                StartFrame(part);
                break;

            case JpgFormat.CodeTables:
                ReadCodeTables(part);
                break;

            case JpgFormat.StepSizes:
                ReadSteps(part);
                break;

            case JpgFormat.RestartInterval when part.Length >= 2:
                unitsBetweenRestarts = (part[0] << 8) | part[1];
                break;

            case JpgFormat.AdobePart when part.Length >= 12 && part.StartsWith("Adobe"u8):
                saysRedGreenBlue = part[11] == 0;
                break;

            case JpgFormat.Scan:
                ReadScan(part);
                break;

            case JpgFormat.ProgressiveFrame:
                throw errors.Create(
                    "It is a progressive JPG, and the engine reads only the ordinary kind.",
                    "Open it in an image editor and save it again as a JPG, with the choice \"progressive\" turned off.");

            case >= JpgFormat.BaselineFrame and <= JpgFormat.LastFrame and not (JpgFormat.Reserved or JpgFormat.ArithmeticConditions):
                throw errors.Create("It is a rare kind of JPG, and the engine reads only the ordinary kind, which is called baseline.");
        }
    }

    private byte ReadMarker()
    {
        if (position < file.Length && file[position] != JpgFormat.MarkerStart)
        {
            throw errors.CreateDamaged("something between its parts does not belong there");
        }

        // There may be more than one 0xFF in front of a marker.
        while (position < file.Length && file[position] == JpgFormat.MarkerStart)
        {
            position++;
        }

        return position < file.Length ? file[position++] : throw errors.CreateMissingPixels();
    }

    private ReadOnlySpan<byte> ReadPart()
    {
        if (position + 2 > file.Length)
        {
            throw errors.CreateMissingPixels();
        }

        int length = (file[position] << 8) | file[position + 1];

        if (length < 2)
        {
            throw errors.CreateDamaged("one of its parts has no length");
        }

        if (position + length > file.Length)
        {
            throw errors.CreateMissingPixels();
        }

        ReadOnlySpan<byte> part = file.Slice(position + 2, length - 2);
        position += length;
        return part;
    }

    private void StartFrame(ReadOnlySpan<byte> part)
    {
        if (frame is not null)
        {
            throw errors.CreateDamaged("it has two headers");
        }

        frame = JpgFrame.Read(part, errors);

        // This stops a tiny file that claims to be enormous before it takes up memory.
        if (frame.BlockCount > (long)(file.Length - position) * MostBlocksPerByte)
        {
            throw errors.CreateMissingPixels();
        }

        foreach (JpgComponent component in frame.Components)
        {
            component.MakeRoom(frame);
        }
    }

    private readonly void ReadSteps(ReadOnlySpan<byte> part)
    {
        while (!part.IsEmpty)
        {
            int bytesPerStep = (part[0] >> 4) == 0 ? 1 : 2;
            int length = 1 + (JpgFormat.SamplesPerBlock * bytesPerStep);

            if (part.Length < length || (part[0] & 0xF) >= TableCount)
            {
                throw errors.CreateDamaged("a table in it is not complete");
            }

            int[] table = new int[JpgFormat.SamplesPerBlock];

            for (int index = 0; index < table.Length; index++)
            {
                table[index] = bytesPerStep == 1 ? part[1 + index] : (part[1 + (index * 2)] << 8) | part[2 + (index * 2)];
            }

            steps[part[0] & 0xF] = table;
            part = part[length..];
        }
    }

    private readonly void ReadCodeTables(ReadOnlySpan<byte> part)
    {
        const int LengthBeforeValues = 1 + JpgCodeTable.LongestCode;

        while (!part.IsEmpty)
        {
            int valueCount = 0;

            for (int index = 1; index < LengthBeforeValues && index < part.Length; index++)
            {
                valueCount += part[index];
            }

            if (part.Length < LengthBeforeValues + valueCount || (part[0] & 0xF) >= TableCount)
            {
                throw errors.CreateDamaged("a table in it is not complete");
            }

            JpgCodeTable table = JpgCodeTable.TryCreate(part[1..LengthBeforeValues], part.Slice(LengthBeforeValues, valueCount))
                ?? throw errors.CreateDamaged("a table in it has too many codes");
            ((part[0] >> 4) == 0 ? firstCodes : otherCodes)[part[0] & 0xF] = table;
            part = part[(LengthBeforeValues + valueCount)..];
        }
    }

    private void ReadScan(ReadOnlySpan<byte> part)
    {
        if (frame is null)
        {
            throw errors.CreateDamaged("its pixels come before its header");
        }

        List<JpgComponent> components = ChooseComponents(frame, part);
        JpgBitReader bits = new(file, position);

        if (components.Count == 1)
        {
            ReadSingle(components[0], ref bits);
        }
        else
        {
            ReadUnits(frame, components, ref bits);
        }

        position = bits.Position;
    }

    /// <summary>Finds the parts of the picture that come next, with the tables for their codes.</summary>
    private readonly List<JpgComponent> ChooseComponents(JpgFrame currentFrame, ReadOnlySpan<byte> part)
    {
        List<JpgComponent> chosen = [];
        int count = part.IsEmpty ? 0 : part[0];

        if (count == 0 || part.Length < 1 + (count * 2))
        {
            throw errors.CreateDamaged("the beginning of its pixels is not complete");
        }

        for (int index = 0; index < count; index++)
        {
            byte id = part[1 + (index * 2)];
            byte tables = part[2 + (index * 2)];
            JpgComponent component = currentFrame.Components.FirstOrDefault(candidate => candidate.Id == id && !chosen.Contains(candidate))
                ?? throw errors.CreateDamaged("its pixels belong to a part that the header does not have");
            component.FirstCodes = firstCodes[(tables >> 4) & 3] ?? throw CreateMissingTable();
            component.OtherCodes = otherCodes[tables & 3] ?? throw CreateMissingTable();
            component.FirstNumberBefore = 0;
            component.IsRead = true;
            chosen.Add(component);
        }

        return chosen;
    }

    private readonly Exception CreateMissingTable()
    {
        return errors.CreateDamaged("a table that it needs is missing");
    }

    /// <summary>Reads pixels in which all parts of the picture take turns, which is the usual way.</summary>
    private readonly void ReadUnits(JpgFrame currentFrame, List<JpgComponent> components, ref JpgBitReader bits)
    {
        for (int unit = 0; unit < currentFrame.UnitsX * currentFrame.UnitsY; unit++)
        {
            RestartIfNeeded(unit, components, ref bits);
            int unitX = unit % currentFrame.UnitsX;
            int unitY = unit / currentFrame.UnitsX;

            foreach (JpgComponent component in components)
            {
                for (int block = 0; block < component.SamplingX * component.SamplingY; block++)
                {
                    int blockX = (unitX * component.SamplingX) + (block % component.SamplingX);
                    int blockY = (unitY * component.SamplingY) + (block / component.SamplingX);
                    ReadBlock(component, blockX, blockY, ref bits);
                }
            }
        }
    }

    /// <summary>Reads pixels that have only one part of the picture. Then there are no blocks that only fill up a unit.</summary>
    private readonly void ReadSingle(JpgComponent component, ref JpgBitReader bits)
    {
        int blocksX = (component.Width + JpgFormat.BlockSize - 1) / JpgFormat.BlockSize;
        int blocksY = (component.Height + JpgFormat.BlockSize - 1) / JpgFormat.BlockSize;
        List<JpgComponent> components = [component];

        for (int block = 0; block < blocksX * blocksY; block++)
        {
            RestartIfNeeded(block, components, ref bits);
            ReadBlock(component, block % blocksX, block / blocksX, ref bits);
        }
    }

    private readonly void RestartIfNeeded(int unit, List<JpgComponent> components, ref JpgBitReader bits)
    {
        if (unitsBetweenRestarts == 0 || unit == 0 || unit % unitsBetweenRestarts != 0)
        {
            return;
        }

        if (!bits.TryRestart())
        {
            throw errors.CreateMissingPixels();
        }

        foreach (JpgComponent component in components)
        {
            component.FirstNumberBefore = 0;
        }
    }

    private readonly void ReadBlock(JpgComponent component, int blockX, int blockY, ref JpgBitReader bits)
    {
        int[] blockSteps = steps[component.StepsIndex] ?? throw CreateMissingTable();
        Span<int> block = stackalloc int[JpgFormat.SamplesPerBlock];

        if (!bits.TryReadCode(component.FirstCodes!, out int firstSize) || firstSize > 15)
        {
            throw CreateUnknownCode(bits);
        }

        component.FirstNumberBefore += bits.ReadNumber(firstSize);
        block[0] = component.FirstNumberBefore * blockSteps[0];
        bool isEven = ReadOtherNumbers(component.OtherCodes!, blockSteps, block, ref bits);

        if (bits.IsPastEnd)
        {
            throw errors.CreateMissingPixels();
        }

        Span<byte> samples = component.GetBlock(blockX, blockY);

        if (isEven)
        {
            JpgBlockTransform.FillEven(block[0], samples, component.SamplesPerRow);
        }
        else
        {
            JpgBlockTransform.Undo(block, samples, component.SamplesPerRow);
        }
    }

    /// <summary>Reads all numbers of a block but the first one. Each code says how many zeros come first, and how large the number is.</summary>
    /// <returns>Whether all of them are zero.</returns>
    private readonly bool ReadOtherNumbers(JpgCodeTable codes, int[] blockSteps, scoped Span<int> block, ref JpgBitReader bits)
    {
        const int SixteenZeros = 0xF0;
        bool isEven = true;

        for (int index = 1; index < JpgFormat.SamplesPerBlock; index++)
        {
            if (!bits.TryReadCode(codes, out int code))
            {
                throw CreateUnknownCode(bits);
            }

            int size = code & 0xF;

            if (size == 0 && code != SixteenZeros)
            {
                break;
            }

            index += code >> 4;

            if (index >= JpgFormat.SamplesPerBlock)
            {
                throw errors.CreateDamaged("a block of its pixels is too long");
            }

            block[JpgFormat.ZigzagOrder[index]] = bits.ReadNumber(size) * blockSteps[index];
            isEven &= size == 0;
        }

        return isEven;
    }

    /// <summary>A file that ends too early looks as if it had unknown codes, so this finds out which of both it is.</summary>
    private readonly Exception CreateUnknownCode(in JpgBitReader bits)
    {
        return bits.HasReachedEnd ? errors.CreateMissingPixels() : errors.CreateDamaged("its pixels cannot be unpacked");
    }

    private readonly Image Paint()
    {
        if (frame is null || frame.Components.Any(component => !component.IsRead))
        {
            throw errors.CreateMissingPixels();
        }

        bool hasLetters = frame.Components.Select(component => component.Id).SequenceEqual("RGB"u8.ToArray());
        return JpgPainter.Paint(frame, saysRedGreenBlue || hasLetters);
    }
}
