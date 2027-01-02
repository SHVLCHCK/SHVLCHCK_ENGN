// 270101_code
// 270101_documentation
using System.Buffers.Binary;

namespace Shvlchck.Manuals;

/// <summary>A picture of a manual, with its size, so that a browser can leave room for it before it is loaded.</summary>
/// <param name="FullPath">The full path of the file.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="ContentType">What a browser calls the kind of picture, such as "image/png".</param>
internal sealed record PictureFile(string FullPath, int Width, int Height, string ContentType)
{
    /// <summary>Gets whether the engine can draw it too, and not only a browser. Of JPEG it reads only the ordinary kind.</summary>
    public bool CanBeDrawn { get; private init; } = true;

    private const int PngWidthPlace = 16;
    private const int PngHeadLength = 24;
    private const int GifWidthPlace = 6;
    private const int GifHeadLength = 10;

    /// <summary>Reads the kind and the size of a picture. The ending of the file does not matter, just as for a browser.</summary>
    /// <returns>The picture, or null when the file is not a PNG, a GIF or a JPEG.</returns>
    public static PictureFile? Read(string fullPath)
    {
        return Read(fullPath, File.ReadAllBytes(fullPath));
    }

    /// <summary>Reads the kind and the size of a picture that is in memory already. It has no path then.</summary>
    /// <returns>The picture, or null when it is not a PNG, a GIF or a JPEG.</returns>
    public static PictureFile? ReadSize(byte[] content)
    {
        return Read("", content);
    }

    private static PictureFile? Read(string fullPath, byte[] content)
    {
        return ReadPng(fullPath, content) ?? ReadGif(fullPath, content) ?? ReadJpeg(fullPath, content);
    }

    /// <summary>Gives the whole picture as an address, for a page that has it inside.</summary>
    public string ToAddress()
    {
        return $"data:{ContentType};base64,{Convert.ToBase64String(File.ReadAllBytes(FullPath))}";
    }

    private static PictureFile? ReadPng(string fullPath, ReadOnlySpan<byte> content)
    {
        return content.Length >= PngHeadLength && content[1..].StartsWith("PNG"u8)
            ? new PictureFile(
                fullPath,
                BinaryPrimitives.ReadInt32BigEndian(content[PngWidthPlace..]),
                BinaryPrimitives.ReadInt32BigEndian(content[(PngWidthPlace + sizeof(int))..]),
                "image/png")
            : null;
    }

    private static PictureFile? ReadGif(string fullPath, ReadOnlySpan<byte> content)
    {
        return content.Length >= GifHeadLength && content.StartsWith("GIF8"u8)
            ? new PictureFile(
                fullPath,
                BinaryPrimitives.ReadUInt16LittleEndian(content[GifWidthPlace..]),
                BinaryPrimitives.ReadUInt16LittleEndian(content[(GifWidthPlace + sizeof(ushort))..]),
                "image/gif")
            : null;
    }

    /// <summary>A JPEG is a row of parts that each say how long they are. The size is in the part that begins the picture itself.</summary>
    private static PictureFile? ReadJpeg(string fullPath, ReadOnlySpan<byte> content)
    {
        const byte PartMark = 0xFF;
        const int FirstPart = 2;
        const int HeadLength = 9;
        const int HeightPlace = 5;

        if (!content.StartsWith((ReadOnlySpan<byte>)[PartMark, 0xD8]))
        {
            return null;
        }

        for (int part = FirstPart; part + HeadLength <= content.Length && content[part] == PartMark;)
        {
            byte kind = content[part + 1];

            // These are the parts with a size. The three that are left out hold tables instead.
            if (kind is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                return new PictureFile(
                    fullPath,
                    BinaryPrimitives.ReadUInt16BigEndian(content[(part + HeightPlace + sizeof(ushort))..]),
                    BinaryPrimitives.ReadUInt16BigEndian(content[(part + HeightPlace)..]),
                    "image/jpeg")
                {
                    CanBeDrawn = kind is 0xC0 or 0xC1,
                };
            }

            part += 2 + BinaryPrimitives.ReadUInt16BigEndian(content[(part + 2)..]);
        }

        return null;
    }
}
