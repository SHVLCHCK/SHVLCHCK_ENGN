// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Audio;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Finds how strong the tones of a short piece of sound are, from low to high.</summary>
internal sealed class ToneMeter
{
    /// <summary>So many groups of tones are told apart.</summary>
    public const int BandCount = 40;

    public const float LowestTone = 40f;
    public const float HighestTone = 16_000f;

    /// <summary>So many samples are looked at together, which is a power of 2. More would tell low tones apart better, but blur short sounds.</summary>
    public const int PieceLength = 2048;

    /// <summary>How much louder the loudest sound is than one that is shown as nothing, in decibels.</summary>
    private const float ShownDecibels = 66f;

    /// <summary>High tones are weaker in nearly all sounds, but ears hear them well. This much is added for each octave above <see cref="LowestTone"/>.</summary>
    private const float DecibelsPerOctave = 2.5f;

    private readonly float[] window = new float[PieceLength];
    private readonly Complex[] turns = new Complex[PieceLength / 2];
    private readonly Complex[] numbers = new Complex[PieceLength];

    public ToneMeter()
    {
        for (int index = 0; index < PieceLength; index++)
        {
            window[index] = 0.5f - (0.5f * MathF.Cos(MathF.Tau * index / PieceLength));
        }

        for (int index = 0; index < turns.Length; index++)
        {
            turns[index] = Complex.FromPolarCoordinates(1.0, -Math.Tau * index / PieceLength);
        }
    }

    /// <summary>Gives the tone in the middle of a group, in hertz.</summary>
    /// <param name="band">The number of the group, from 0. Parts of one are fine too.</param>
    public static float FindTone(float band)
    {
        return LowestTone * MathF.Pow(HighestTone / LowestTone, (band + 0.5f) / BandCount);
    }

    /// <summary>Gives where a tone is, as a part of the way from the lowest to the highest one.</summary>
    public static float FindShare(float tone)
    {
        return MathF.Log(tone / LowestTone) / MathF.Log(HighestTone / LowestTone);
    }

    /// <summary>Measures a piece of sound.</summary>
    /// <param name="samples">As many samples as <see cref="PieceLength"/>, from the oldest to the newest.</param>
    /// <param name="bands">Gets how strong each group is, from 0 for nothing to 1.</param>
    public void Measure(ReadOnlySpan<float> samples, Span<float> bands)
    {
        for (int index = 0; index < PieceLength; index++)
        {
            numbers[index] = samples[index] * window[index];
        }

        Transform();

        for (int band = 0; band < bands.Length; band++)
        {
            float power = FindStrongest(FindTone(band - 0.5f), FindTone(band + 0.5f));
            float octaves = MathF.Log2(FindTone(band) / LowestTone);
            float decibels = (10f * MathF.Log10(power + 1e-12f)) + (octaves * DecibelsPerOctave);
            bands[band] = Math.Clamp(1f + (decibels / ShownDecibels), 0f, 1f);
        }
    }

    /// <summary>Finds the strongest tone between two. A pure tone at full volume gives 1.</summary>
    private float FindStrongest(float from, float to)
    {
        const float TonesPerNumber = (float)SoundMixer.SamplesPerSecond / PieceLength;
        const float WholeTone = PieceLength / 4f;
        int first = (int)MathF.Round(from / TonesPerNumber);
        int last = Math.Max(first, (int)MathF.Round(to / TonesPerNumber) - 1);
        double strongest = 0.0;

        for (int index = Math.Max(1, first); index <= last; index++)
        {
            Complex number = numbers[index];
            strongest = Math.Max(strongest, (number.Real * number.Real) + (number.Imaginary * number.Imaginary));
        }

        return (float)(strongest / (WholeTone * WholeTone));
    }

    /// <summary>Turns samples into the strengths of their tones: the fast Fourier transform.</summary>
    private void Transform()
    {
        int bits = BitOperations.Log2(PieceLength);

        for (int index = 0; index < PieceLength; index++)
        {
            int other = ReverseBits(index, bits);

            if (other > index)
            {
                (numbers[index], numbers[other]) = (numbers[other], numbers[index]);
            }
        }

        for (int length = 2; length <= PieceLength; length *= 2)
        {
            int half = length / 2;
            int stride = PieceLength / length;

            for (int start = 0; start < PieceLength; start += length)
            {
                for (int index = 0; index < half; index++)
                {
                    Complex even = numbers[start + index];
                    Complex odd = numbers[start + index + half] * turns[index * stride];
                    numbers[start + index] = even + odd;
                    numbers[start + index + half] = even - odd;
                }
            }
        }
    }

    private static int ReverseBits(int number, int bits)
    {
        int reversed = 0;

        for (int bit = 0; bit < bits; bit++)
        {
            reversed = (reversed << 1) | ((number >> bit) & 1);
        }

        return reversed;
    }
}
