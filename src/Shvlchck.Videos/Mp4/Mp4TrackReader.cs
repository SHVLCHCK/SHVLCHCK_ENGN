// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Videos.Mp4;

/// <summary>Reads one track of an .mp4 file, whose facts are spread over several tables.</summary>
internal static class Mp4TrackReader
{
    /// <summary>The version and the flags with which most boxes begin.</summary>
    private const int VersionLength = 4;

    /// <summary>More than an hour of pictures. A damaged file could ask for so many that the memory is full.</summary>
    private const int MostSamples = 1_000_000;

    /// <summary>Reads a track, or gives null when it has neither pictures nor sound.</summary>
    /// <param name="track">The box of the track.</param>
    /// <param name="fileLength">The length of the file, which no sample may leave.</param>
    public static Mp4Track? Read(Mp4Box track, int fileLength)
    {
        Mp4Box media = track.Get("mdia");
        Mp4Box header = media.Get("mdhd");
        bool isLongHeader = header.ReadByte(0) == 1;
        int unitsPerSecond = header.ReadInteger(isLongHeader ? 20 : 12);

        if (unitsPerSecond <= 0)
        {
            throw Mp4Box.CreateError("A track does not say how long its units of time are.");
        }

        Mp4Box tables = media.Get("minf").Get("stbl");
        Mp4Box descriptions = tables.Get("stsd");

        if (descriptions.ReadUnsigned(VersionLength) != 1)
        {
            throw Mp4Box.CreateError("A track is compressed in more than one way.");
        }

        Mp4Box description = descriptions.GetBoxAt(VersionLength + sizeof(uint), out _);
        long[] starts = ReadStarts(tables, out long length);
        Mp4Track result = new(description.Name, unitsPerSecond, length, ReadFirstShown(track), ReadSamples(tables, starts, fileLength));

        return description.Name switch
        {
            "av01" => result with { Width = description.ReadShort(24), Height = description.ReadShort(26) },
            "Opus" => result with { ChannelCount = description.ReadShort(16) },
            _ => null,
        };
    }

    /// <summary>Reads the list of edits, of which the engine's videos have one: where in the track the video begins.</summary>
    private static long ReadFirstShown(Mp4Box track)
    {
        if (!track.TryGet("edts", out Mp4Box edits))
        {
            return 0;
        }

        Mp4Box list = edits.Get("elst");
        bool isLong = list.ReadByte(0) == 1;

        if (list.ReadUnsigned(VersionLength) != 1)
        {
            throw Mp4Box.CreateError("A track is cut in more than one place.");
        }

        long firstShown = isLong ? list.ReadLong(16) : list.ReadInteger(12);
        return firstShown >= 0 ? firstShown : throw Mp4Box.CreateError("A track begins later than the video.");
    }

    /// <summary>Reads when each sample begins.</summary>
    /// <param name="tables">The tables of the track.</param>
    /// <param name="end">When the last one ends.</param>
    private static long[] ReadStarts(Mp4Box tables, out long end)
    {
        const int EntryLength = 8;
        Mp4Box times = tables.Get("stts");
        int entryCount = times.ReadCount(VersionLength, EntryLength);
        List<long> starts = [];
        end = 0;

        for (int entry = 0; entry < entryCount; entry++)
        {
            int place = VersionLength + sizeof(uint) + (entry * EntryLength);
            uint count = times.ReadUnsigned(place);
            uint length = times.ReadUnsigned(place + sizeof(uint));

            if (count > MostSamples - starts.Count)
            {
                throw Mp4Box.CreateError("A track has far too many parts.");
            }

            for (uint index = 0; index < count; index++)
            {
                starts.Add(end);
                end += length;
            }
        }

        return [.. starts];
    }

    /// <summary>Works out where each sample is. The file has groups of them, and says for each group where it begins.</summary>
    private static Mp4Sample[] ReadSamples(Mp4Box tables, long[] starts, int fileLength)
    {
        int[] lengths = ReadLengths(tables, starts.Length);
        long[] groupOffsets = ReadGroupOffsets(tables);
        Mp4Sample[] samples = new Mp4Sample[lengths.Length];
        int sample = 0;

        foreach ((long groupOffset, int count) in groupOffsets.Zip(ReadGroupCounts(tables, groupOffsets.Length)))
        {
            long offset = groupOffset;

            for (int index = 0; index < count && sample < samples.Length; index++)
            {
                if (offset < 0 || offset > fileLength - lengths[sample])
                {
                    throw Mp4Box.CreateError("Some of it is behind the end of the file, so the file is damaged or was cut off.");
                }

                samples[sample] = new Mp4Sample((int)offset, lengths[sample], starts[sample]);
                offset += lengths[sample];
                sample++;
            }
        }

        return sample == samples.Length ? samples : throw Mp4Box.CreateError("It does not say where all of its parts are.");
    }

    private static int[] ReadLengths(Mp4Box tables, int sampleCount)
    {
        const int EntryLength = 4;
        Mp4Box table = tables.Get("stsz");

        // The engine's videos never use the short form, in which all samples have the same length.
        int count = table.ReadCount(VersionLength + sizeof(uint), EntryLength);

        if (count != sampleCount)
        {
            throw Mp4Box.CreateError("Its tables do not fit together.");
        }

        int[] lengths = new int[count];

        for (int index = 0; index < count; index++)
        {
            lengths[index] = table.ReadInteger(VersionLength + (2 * sizeof(uint)) + (index * EntryLength));

            if (lengths[index] <= 0)
            {
                throw Mp4Box.CreateError("One of its parts is empty.");
            }
        }

        return lengths;
    }

    private static long[] ReadGroupOffsets(Mp4Box tables)
    {
        // Files above 4 GB have the second table instead, and some programs always write that one.
        bool isShort = tables.TryGet("stco", out Mp4Box table);
        table = isShort ? table : tables.Get("co64");
        int entryLength = isShort ? sizeof(uint) : sizeof(long);
        long[] offsets = new long[table.ReadCount(VersionLength, entryLength)];

        for (int index = 0; index < offsets.Length; index++)
        {
            int place = VersionLength + sizeof(uint) + (index * entryLength);
            offsets[index] = isShort ? table.ReadUnsigned(place) : table.ReadLong(place);
        }

        return offsets;
    }

    /// <summary>Reads how many samples each group has. An entry counts for all groups until the next entry.</summary>
    private static int[] ReadGroupCounts(Mp4Box tables, int groupCount)
    {
        const int EntryLength = 12;
        Mp4Box table = tables.Get("stsc");
        int entryCount = table.ReadCount(VersionLength, EntryLength);
        int[] counts = new int[groupCount];

        for (int entry = 0; entry < entryCount; entry++)
        {
            int place = VersionLength + sizeof(uint) + (entry * EntryLength);
            long first = table.ReadUnsigned(place) - 1L;
            long end = entry + 1 < entryCount ? table.ReadUnsigned(place + EntryLength) - 1L : groupCount;

            for (long group = Math.Max(first, 0); group < Math.Min(end, groupCount); group++)
            {
                counts[group] = table.ReadInteger(place + sizeof(uint));
            }
        }

        return counts;
    }
}
