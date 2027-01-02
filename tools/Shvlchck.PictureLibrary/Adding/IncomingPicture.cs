// 270101_code
// 270101_documentation
using System.Buffers.Binary;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Adding;

/// <summary>A file from outside that can be a picture of the library.</summary>
/// <param name="FileName">Its name, which messages say.</param>
/// <param name="Bytes">The whole file, which becomes the picture as it is.</param>
/// <param name="Image">What is in it.</param>
internal sealed record IncomingPicture(string FileName, byte[] Bytes, Image Image)
{
    /// <summary>A card has room for no larger size.</summary>
    public const int LargestSide = 4096;

    /// <summary>Where the width and the height are in every PNG file, which are read before the whole picture is.</summary>
    private const int SizeEnd = 24;

    private static readonly byte[] Signature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0d, 0x0a, 0x1a, 0x0a];

    /// <summary>Finds out whether a file can be a picture.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="bytes">Its contents.</param>
    /// <returns>The picture.</returns>
    /// <exception cref="ShvlchckException">Thrown when it cannot be one. The message is for the person who chose the file.</exception>
    public static IncomingPicture Read(string fileName, byte[] bytes)
    {
        if (!bytes.AsSpan().StartsWith(Signature))
        {
            throw CreateMistake($"'{fileName}' is not a PNG picture. Save it as PNG in your paint program, and drag that file here.");
        }

        if (bytes.Length >= SizeEnd)
        {
            uint width = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(SizeEnd - 8));
            uint height = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(SizeEnd - 4));

            if (width > LargestSide || height > LargestSide)
            {
                throw CreateMistake($"'{fileName}' is {width} x {height} pixels. The library takes up to {LargestSide} in each direction, so make it smaller first.");
            }
        }

        Image image = Decode(fileName, bytes);
        return HasAnything(image)
            ? new IncomingPicture(fileName, bytes, image)
            : throw CreateMistake($"'{fileName}' is completely see-through, so there is nothing to see in it.");
    }

    private static Image Decode(string fileName, byte[] bytes)
    {
        try
        {
            return Image.FromPng(bytes, fileName);
        }
        catch (ShvlchckException exception)
        {
            throw new ShvlchckException(
                LibraryPictures.ErrorCode, $"'{fileName}' is a broken PNG, so it cannot be read. Save it again, and drag it here.", exception);
        }
    }

    private static bool HasAnything(Image image)
    {
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image.GetPixel(x, y).Alpha > 0f)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static ShvlchckException CreateMistake(string message)
    {
        return new ShvlchckException(LibraryPictures.ErrorCode, message);
    }
}
