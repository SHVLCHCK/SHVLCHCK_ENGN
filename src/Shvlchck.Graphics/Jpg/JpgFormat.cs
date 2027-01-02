// 270101_code
// 270101_documentation
namespace Shvlchck.Graphics.Jpg;

/// <summary>Numbers from the JPG standard, which is ITU-T T.81. Every part of a file begins with 0xFF and one of these markers.</summary>
internal static class JpgFormat
{
    public const byte MarkerStart = 0xFF;

    public const byte BaselineFrame = 0xC0;

    /// <summary>It differs from baseline only in having up to four code tables of each kind.</summary>
    public const byte ExtendedFrame = 0xC1;

    public const byte ProgressiveFrame = 0xC2;

    public const byte LastFrame = 0xCF;

    public const byte CodeTables = 0xC4;

    /// <summary>It is between the markers for frames, but is not one.</summary>
    public const byte Reserved = 0xC8;

    /// <summary>It is between the markers for frames, but is not one.</summary>
    public const byte ArithmeticConditions = 0xCC;

    public const byte FirstRestart = 0xD0;

    public const byte LastRestart = 0xD7;

    public const byte Start = 0xD8;

    public const byte End = 0xD9;

    public const byte Scan = 0xDA;

    public const byte StepSizes = 0xDB;

    public const byte RestartInterval = 0xDD;

    /// <summary>Adobe's programs say in this part how the colors are stored.</summary>
    public const byte AdobePart = 0xEE;

    /// <summary>A block has 8 by 8 samples.</summary>
    public const int BlockSize = 8;

    public const int SamplesPerBlock = BlockSize * BlockSize;

    /// <summary>The largest number of blocks that one part of a picture has in each direction.</summary>
    public const int LargestSampling = 4;

    /// <summary>Where each number of a block belongs, in the order in which the file has them.</summary>
    public static ReadOnlySpan<byte> ZigzagOrder =>
    [
        0, 1, 8, 16, 9, 2, 3, 10,
        17, 24, 32, 25, 18, 11, 4, 5,
        12, 19, 26, 33, 40, 48, 41, 34,
        27, 20, 13, 6, 7, 14, 21, 28,
        35, 42, 49, 56, 57, 50, 43, 36,
        29, 22, 15, 23, 30, 37, 44, 51,
        58, 59, 52, 45, 38, 31, 39, 46,
        53, 60, 61, 54, 47, 55, 62, 63,
    ];

    /// <summary>Whether a file begins as a JPG picture.</summary>
    public static bool IsJpg(ReadOnlySpan<byte> file)
    {
        return file.Length >= 3 && file[0] == MarkerStart && file[1] == Start && file[2] == MarkerStart;
    }
}
