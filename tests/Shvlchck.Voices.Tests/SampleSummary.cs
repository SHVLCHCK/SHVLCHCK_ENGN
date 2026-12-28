// 261227_code
// 261227_documentation
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Shvlchck.Voices.Tests;

/// <summary>The samples of a line in a few numbers. tools/Shvlchck.VoiceReferences wrote the same for the editor.</summary>
/// <param name="Count">How many samples there are.</param>
/// <param name="Checksum">Changes when a single bit of a sample does.</param>
/// <param name="Loudness">The root of the average square of the samples, which are whole numbers up to 32767.</param>
internal sealed record SampleSummary(int Count, string Checksum, double Loudness)
{
    private const int ChecksumLength = 16;

    /// <summary>Nobody hears a smaller difference.</summary>
    private const double LoudnessTolerance = 5;

    /// <summary>
    /// Sines and powers can differ in the last bit between systems and processors. The editor made the references on Windows, so on
    /// other computers a line only has to be as long and as loud.
    /// </summary>
    private static readonly bool IsLikeTheEditorsComputer =
        OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64;

    public static SampleSummary Create(float[] samples)
    {
        short[] rounded = [.. samples.Select(sample => checked((short)(sample * 32_768f)))];
        string checksum = Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(rounded.AsSpan())))[..ChecksumLength];
        double loudness = Math.Sqrt(rounded.Sum(sample => (double)sample * sample) / Math.Max(rounded.Length, 1));
        return new SampleSummary(rounded.Length, checksum, loudness);
    }

    public static SampleSummary Parse(string count, string checksum, string loudness)
    {
        return new SampleSummary(
            int.Parse(count, CultureInfo.InvariantCulture), checksum, double.Parse(loudness, CultureInfo.InvariantCulture));
    }

    public void AssertIsEqual(float[] samples, string place)
    {
        SampleSummary actual = Create(samples);
        bool isEqual = actual.Count == Count && (IsLikeTheEditorsComputer
            ? actual.Checksum == Checksum
            : Math.Abs(actual.Loudness - Loudness) <= LoudnessTolerance);
        Assert.True(isEqual, $"The sound differs from the editor's in {place}. It is {actual}, but the editor has {this}.");
    }
}
