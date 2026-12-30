// 261229_code
// 261229_documentation
using System.Buffers.Binary;
using System.IO.Compression;
using Shvlchck.Graphics.Png;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Writes PNG pictures with a table of up to 256 colors.</summary>
internal static class PngFile
{
    public static byte[] Write(Pixels picture)
    {
        ColorTable table = ColorTable.Create([picture], ColorTable.MostColors);
        TablePicture numbers = TablePicture.Spread(picture, table);
        byte[] header = new byte[PngFormat.HeaderLength];
        BinaryPrimitives.WriteInt32BigEndian(header, picture.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), picture.Height);
        header[8] = 8;
        header[9] = (byte)PngColorType.Palette;

        using MemoryStream file = new();
        file.Write(PngFormat.Signature);
        WriteChunk(file, PngFormat.HeaderChunk, header);
        WriteChunk(file, PngFormat.PaletteChunk, [.. table.Colors.SelectMany(color => (byte[])[color.Red, color.Green, color.Blue])]);
        WriteChunk(file, PngFormat.DataChunk, Compress(numbers));
        WriteChunk(file, PngFormat.EndChunk, []);
        return file.ToArray();
    }

    /// <summary>Numbers of a table are no amounts, so no row is stored as the difference from another one.</summary>
    private static byte[] Compress(TablePicture picture)
    {
        using MemoryStream compressed = new();

        using (ZLibStream compressor = new(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            for (int y = 0; y < picture.Height; y++)
            {
                compressor.WriteByte(0);
                compressor.Write(picture.Numbers.AsSpan(y * picture.Width, picture.Width));
            }
        }

        return compressed.ToArray();
    }

    private static void WriteChunk(MemoryStream file, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        byte[] number = new byte[PngFormat.FieldLength];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        byte[] typeAndData = [.. type, .. data];
        file.Write(typeAndData);
        BinaryPrimitives.WriteUInt32BigEndian(number, PngChecksum.Calculate(typeAndData));
        file.Write(number);
    }
}
