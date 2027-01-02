// 270101_code
// 270101_documentation
using System.Runtime.CompilerServices;

namespace Shvlchck.Graphics.Jpg;

/// <summary>
/// Turns the 64 numbers of a block into 64 samples. Each number says how strong one wave is, and the samples are the sum of all
/// waves. This is the inverse cosine transform of the standard, first for the columns and then for the rows.
/// </summary>
/// <remarks>It uses whole numbers only, so the same file gives the same picture on every computer.</remarks>
internal static class JpgBlockTransform
{
    private const int FractionBits = 13;

    /// <summary>The columns keep this many bits after the point, so that the rounding between the two steps cannot be seen.</summary>
    private const int KeptBits = 3;

    /// <summary>A sample of 0 in the file means half brightness.</summary>
    private const int MiddleSample = 128;

    // Half of the cosine of 1/16 to 7/16 of half a turn, times two to the power of FractionBits.
    private const int Cosine1 = 4017;
    private const int Cosine2 = 3784;
    private const int Cosine3 = 3406;
    private const int Cosine4 = 2896;
    private const int Cosine5 = 2276;
    private const int Cosine6 = 1567;
    private const int Cosine7 = 799;

    /// <summary>Adds up the waves of a block.</summary>
    /// <param name="block">The strengths of the waves. They are overwritten.</param>
    /// <param name="samples">Where the samples go. The first one is the upper left one.</param>
    /// <param name="samplesPerRow">How far the rows are from each other in it.</param>
    public static void Undo(Span<int> block, Span<byte> samples, int samplesPerRow)
    {
        for (int column = 0; column < JpgFormat.BlockSize; column++)
        {
            UndoLine(block[column..], JpgFormat.BlockSize, FractionBits - KeptBits, 0);
        }

        for (int row = 0; row < JpgFormat.BlockSize; row++)
        {
            Span<int> line = block.Slice(row * JpgFormat.BlockSize, JpgFormat.BlockSize);
            UndoLine(line, 1, FractionBits + KeptBits, MiddleSample);
            Span<byte> target = samples.Slice(row * samplesPerRow, JpgFormat.BlockSize);

            for (int column = 0; column < JpgFormat.BlockSize; column++)
            {
                target[column] = (byte)Math.Clamp(line[column], byte.MinValue, byte.MaxValue);
            }
        }
    }

    /// <summary>Gives all samples of a block that has only one brightness. Many blocks are like that.</summary>
    /// <param name="strength">The first number of the block, which is eight times the brightness.</param>
    /// <param name="samples">Where the samples go.</param>
    /// <param name="samplesPerRow">How far the rows are from each other in it.</param>
    public static void FillEven(int strength, Span<byte> samples, int samplesPerRow)
    {
        byte sample = (byte)Math.Clamp(((strength + 4) >> 3) + MiddleSample, byte.MinValue, byte.MaxValue);

        for (int row = 0; row < JpgFormat.BlockSize; row++)
        {
            samples.Slice(row * samplesPerRow, JpgFormat.BlockSize).Fill(sample);
        }
    }

    /// <summary>
    /// Waves with an even number are the same in both halves of the line, and those with an odd number are turned over. So
    /// each sum is used twice, once with plus and once with minus.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void UndoLine(Span<int> line, int step, int shift, int middle)
    {
        int wave0 = line[0];
        int wave1 = line[step];
        int wave2 = line[2 * step];
        int wave3 = line[3 * step];
        int wave4 = line[4 * step];
        int wave5 = line[5 * step];
        int wave6 = line[6 * step];
        int wave7 = line[7 * step];

        int rounding = (1 << (shift - 1)) + (middle << shift);
        int sum = ((wave0 + wave4) * Cosine4) + rounding;
        int difference = ((wave0 - wave4) * Cosine4) + rounding;
        int outer = (wave2 * Cosine2) + (wave6 * Cosine6);
        int inner = (wave2 * Cosine6) - (wave6 * Cosine2);
        int even0 = sum + outer;
        int even1 = difference + inner;
        int even2 = difference - inner;
        int even3 = sum - outer;

        int odd0 = (wave1 * Cosine1) + (wave3 * Cosine3) + (wave5 * Cosine5) + (wave7 * Cosine7);
        int odd1 = (wave1 * Cosine3) - (wave3 * Cosine7) - (wave5 * Cosine1) - (wave7 * Cosine5);
        int odd2 = (wave1 * Cosine5) - (wave3 * Cosine1) + (wave5 * Cosine7) + (wave7 * Cosine3);
        int odd3 = (wave1 * Cosine7) - (wave3 * Cosine5) + (wave5 * Cosine3) - (wave7 * Cosine1);

        line[0] = (even0 + odd0) >> shift;
        line[step] = (even1 + odd1) >> shift;
        line[2 * step] = (even2 + odd2) >> shift;
        line[3 * step] = (even3 + odd3) >> shift;
        line[4 * step] = (even3 - odd3) >> shift;
        line[5 * step] = (even2 - odd2) >> shift;
        line[6 * step] = (even1 - odd1) >> shift;
        line[7 * step] = (even0 - odd0) >> shift;
    }
}
