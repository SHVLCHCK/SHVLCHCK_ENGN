// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Tests.Shared;

/// <summary>Finds which tones are in a sound.</summary>
internal static class Spectrum
{
    /// <summary>Finds how strong each tone is.</summary>
    /// <param name="samples">The sound. Their number must be a power of two.</param>
    /// <returns>The energy of each tone. The number of a tone says how often it vibrates in the whole sound.</returns>
    public static double[] GetEnergies(ReadOnlySpan<double> samples)
    {
        if (!BitOperations.IsPow2(samples.Length))
        {
            throw new ArgumentException("The number of samples must be a power of two.", nameof(samples));
        }

        Complex[] values = SortByReversedBits(samples);

        for (int size = 2; size <= values.Length; size *= 2)
        {
            JoinHalves(values, size);
        }

        return [.. values.Take(values.Length / 2).Select(value => (value.Real * value.Real) + (value.Imaginary * value.Imaginary))];
    }

    private static Complex[] SortByReversedBits(ReadOnlySpan<double> samples)
    {
        Complex[] sorted = new Complex[samples.Length];
        int target = 0;

        foreach (double sample in samples)
        {
            sorted[target] = sample;
            int bit = samples.Length / 2;

            while (bit > 0 && (target & bit) != 0)
            {
                target ^= bit;
                bit /= 2;
            }

            target |= bit;
        }

        return sorted;
    }

    /// <summary>Makes the tones of each piece from the tones of its even and its odd samples.</summary>
    private static void JoinHalves(Complex[] values, int size)
    {
        int half = size / 2;
        Complex[] turns = [.. Enumerable.Range(0, half).Select(index => Complex.FromPolarCoordinates(1.0, -Math.Tau * index / size))];

        for (int start = 0; start < values.Length; start += size)
        {
            for (int index = 0; index < half; index++)
            {
                Complex even = values[start + index];
                Complex odd = values[start + index + half] * turns[index];
                values[start + index] = even + odd;
                values[start + index + half] = even - odd;
            }
        }
    }
}
